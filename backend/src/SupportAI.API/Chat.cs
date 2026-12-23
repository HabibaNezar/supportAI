using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Diagnostics;

public record ChatInput(string Message);
public sealed record Grant(string User,Guid Conversation,Guid Request,DateTime Expiry)
{
    public ConcurrentDictionary<string,Citation> Evidence { get; }=new();
    public int Calls;
}
public sealed class Grants
{
    private readonly ConcurrentDictionary<string,Grant> entries=new();
    public string Issue(Grant grant)
    {
        var token=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        entries[token]=grant;
        return token;
    }
    public Grant? Resolve(string key)=>entries.TryGetValue(key,out var g)&&g.Expiry>DateTime.UtcNow?g:null;
    public void Revoke(string key)=>entries.TryRemove(key,out _);
}
public static class Chat
{
    public static void MapChat(this WebApplication app)
    {
        var group=app.MapGroup("/api/chat/conversations").RequireAuthorization(p=>p.RequireRole("Customer"));
        group.MapGet("/",async(ClaimsPrincipal p,SupportDb db,CancellationToken ct)=>
            await db.Conversations.Where(x=>x.CustomerId==p.Id()).OrderByDescending(x=>x.Created).Take(100).ToListAsync(ct));
        group.MapPost("/",async(ClaimsPrincipal p,SupportDb db,CancellationToken ct)=>{
            var conversation=new Conversation{CustomerId=p.Id(),Title="New conversation"};
            db.Add(conversation);await db.SaveChangesAsync(ct);
            return Results.Ok(conversation);
        }).RequireRateLimiting("bounded");
        group.MapGet("/{id:guid}/messages",async(Guid id,ClaimsPrincipal p,SupportDb db,CancellationToken ct)=>{
            if(!await db.Conversations.AnyAsync(x=>x.Id==id&&x.CustomerId==p.Id(),ct))return Results.NotFound();
            var messages=await db.Messages.Where(x=>x.ConversationId==id).OrderBy(x=>x.Created).ToListAsync(ct);
            var drafts=await db.Drafts.Where(x=>x.CustomerId==p.Id()&&x.ConversationId==id&&x.State=="Pending"&&x.Expires>DateTime.UtcNow).ToListAsync(ct);
            return Results.Ok(new {messages,drafts});
        });
        group.MapPost("/{id:guid}/messages",Send).RequireRateLimiting("bounded");
    }
    private static async Task<IResult> Send(Guid id,ChatInput input,HttpContext ctx,SupportDb db,IAgentService agent,Grants grants,CancellationToken ct)
    {
        if(!Rules.Text(input.Message,2000))return Results.BadRequest();
        var user=ctx.User.Id();
        var c=await db.Conversations.SingleOrDefaultAsync(x=>x.Id==id&&x.CustomerId==user,ct);
        if(c==null)return Results.NotFound();
        var request=Guid.Parse(ctx.TraceIdentifier);
        var history=await db.Messages.Where(x=>x.ConversationId==id).OrderByDescending(x=>x.Created).Take(6)
            .Select(x=>new Turn(x.Role,x.Content.Substring(0,600))).ToListAsync(ct);
        history.Reverse();
        var grant=new Grant(user,id,request,DateTime.UtcNow.AddSeconds(65));
        var capability=grants.Issue(grant);
        var timer=Stopwatch.StartNew();
        var log=new AgentActionLog{Tool="Chat",ConversationId=id,RequestId=request};
        var sent=DateTime.UtcNow;
        try
        {
            var reply=await agent.ReplyAsync(new(request,id,input.Message.Trim(),history.ToArray()),capability,ct);
            var normalized=Rules.Normalize(reply.Answer);
            var citations=normalized.Unsupported?Array.Empty<Citation>():grant.Evidence.Values.ToArray();
            foreach(var source in citations)
                if(!await db.Documents.AnyAsync(x=>x.Id==source.DocumentId&&x.Version==source.Version&&x.Active&&x.State=="Indexed",ct))
                    throw new AgentUnavailable(AgentFailure.RetiredSource);
            var draft=await db.Drafts.SingleOrDefaultAsync(d=>d.RequestId==request&&d.CustomerId==user,ct);
            var answer=draft!=null?"Review the proposed ticket below. Nothing has been submitted yet.":normalized.Answer;
            if(c.Title=="New conversation")c.Title=input.Message.Trim()[..Math.Min(60,input.Message.Trim().Length)];
            db.Messages.AddRange(new Message{ConversationId=id,Role="user",RequestId=request,Content=input.Message.Trim(),Created=sent},
                new Message{ConversationId=id,Role="assistant",RequestId=request,Content=answer,Evidence=JsonSerializer.Serialize(citations,JsonSerializerOptions.Web)});
            log.Success=true;
            return Results.Ok(new {requestId=request,answer,citations,draft});
        }
        catch(AgentUnavailable failure)
        {
            ctx.RequestServices.GetRequiredService<ILogger<Program>>().LogWarning(
                "Chat {RequestId} failed {Reason} upstream {Status} after {Ms} ms with {Calls} callbacks and {Turns} history turns",
                request,failure.Reason,failure.WorkflowStatus,timer.ElapsedMilliseconds,grant.Calls,history.Count);
            return Results.Problem("Assistant unavailable. Please try again later.",statusCode:502);
        }
        finally
        {
            grants.Revoke(capability);
            log.DurationMs=(int)timer.ElapsedMilliseconds;
            db.Actions.Add(log);
            await db.SaveChangesAsync(CancellationToken.None);
        }
    }
}
