using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

public record ToolInput(string? Number,string? TicketId,string? Title,string? Description,string? Category,string? Priority,string? Question);
public static class AgentTools
{
    public static bool Trusted(HttpContext ctx,IConfiguration config)
    {
        var supplied=ctx.Request.Headers["X-SupportAI-Service"].ToString();
        var expected=config["Agent:ServiceKey"];
        return expected is {Length:>=32} && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(supplied),Encoding.UTF8.GetBytes(expected));
    }

    public static void MapAgentTools(this WebApplication app)
    {
        app.MapPost("/internal/agent/{tool}",Run).RequireRateLimiting("bounded");
    }

    static async Task<IResult> Run(string tool,ToolInput input,HttpContext ctx,IConfiguration config,Grants grants,SupportDb db,CancellationToken ct)
    {
        if(!Trusted(ctx,config))return Results.Unauthorized();
        var grant=grants.Resolve(ctx.Request.Headers["X-SupportAI-Delegation"].ToString());
        if(grant==null||Interlocked.Increment(ref grant.Calls)>8)return Results.Forbid();
        if(tool is not ("GetOrderStatus" or "GetCustomerOrders" or "GetTicketStatus" or "PrepareSupportTicket" or "SearchKnowledgeBase"))
            return Results.NotFound();
        if(!await db.Conversations.AnyAsync(c=>c.Id==grant.Conversation&&c.CustomerId==grant.User,ct))return Results.Forbid();
        var timer=Stopwatch.StartNew();
        var log=new AgentActionLog{ConversationId=grant.Conversation,RequestId=grant.Request,Tool=tool};
        IResult Success(object data){ log.Success=true;return Results.Ok(data); }
        try
        {
            var orders=db.Orders.Where(o=>o.CustomerId==grant.User);
            switch(tool)
            {
                case "GetCustomerOrders":
                    return Success(new {orders=await orders.OrderByDescending(o=>o.Created).Take(10)
                        .Select(o=>new {o.Number,o.Status,o.Expected}).ToListAsync(ct)});
                case "GetOrderStatus":
                    if(!Rules.Text(input.Number,40))return Results.BadRequest();
                    var order=await orders.Where(o=>o.Number==input.Number).Select(o=>new {o.Number,o.Status,o.Expected,
                        asOfUtc=DateTime.UtcNow,overdue=o.Expected<DateTime.UtcNow&&o.Status=="Shipped",
                        calendarDaysLate=o.Status=="Shipped"&&o.Expected<DateTime.UtcNow?EF.Functions.DateDiffDay(o.Expected,DateTime.UtcNow):0}).SingleOrDefaultAsync(ct);
                    return order==null?Results.NotFound():Success(order);
                case "GetTicketStatus":
                    if(!Guid.TryParse(input.TicketId,out var id))return Results.BadRequest();
                    var ticket=await db.Tickets.Where(t=>t.CustomerId==grant.User&&t.Id==id)
                        .Select(t=>new {t.Id,t.Status,t.Category,t.Priority}).SingleOrDefaultAsync(ct);
                    return ticket==null?Results.NotFound():Success(ticket);
                case "PrepareSupportTicket":
                    if(!Rules.Text(input.Title,120)||!Rules.Text(input.Description,2000)||!Rules.Category(input.Category)
                        ||!Rules.Priority(input.Priority))return Results.BadRequest();
                    Guid? orderId=null;
                    if(!string.IsNullOrWhiteSpace(input.Number)){
                        orderId=await orders.Where(o=>o.Number==input.Number).Select(o=>(Guid?)o.Id).SingleOrDefaultAsync(ct);
                        if(orderId==null)return Results.NotFound();
                    }
                    if(!await db.Drafts.AnyAsync(d=>d.RequestId==grant.Request,ct))
                        db.Drafts.Add(new(){ConversationId=grant.Conversation,RequestId=grant.Request,CustomerId=grant.User,
                            Title=input.Title!.Trim(),Description=input.Description!.Trim(),OrderId=orderId,Category=input.Category!,Priority=input.Priority!});
                    return Success(new {state="Pending customer confirmation"});
                default:
                    if(!Rules.Text(input.Question,600))return Results.BadRequest();
                    var index=ctx.RequestServices.GetRequiredService<PolicyIndex>();
                    var active=await db.Documents.Where(d=>d.Active&&d.State=="Indexed").ToListAsync(ct);
                    var hits=await index.Find(input.Question!,active,ct);
                    foreach(var hit in hits)grant.Evidence[hit.Source.ChunkId]=hit.Source;
                    return Success(new {sources=hits.Select(h=>new {h.Source,h.Text})});
            }
        }
        finally
        {
            log.DurationMs=(int)timer.ElapsedMilliseconds;
            db.Actions.Add(log);
            await db.SaveChangesAsync(CancellationToken.None);
        }
    }
}

