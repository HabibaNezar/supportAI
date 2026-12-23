public record NewTicket(string Title,string Description);
public record EditTicket(string Value,string? Version);
public static class Cases
{
    static IQueryable<Ticket> Visible(SupportDb db,ClaimsPrincipal p)
    {
        var uid=p.Id();
        return p.IsInRole("Customer") ? db.Tickets.Where(t=>t.CustomerId==uid)
            : db.Tickets.Where(t=>t.AssigneeId==null||t.AssigneeId==uid);
    }

    public static void MapCases(this WebApplication app)
    {
        var customer=app.MapGroup("/api").RequireAuthorization(a=>a.RequireRole("Customer"));
        customer.MapGet("/orders",async(ClaimsPrincipal p,SupportDb db,CancellationToken ct)=>
            await db.Orders.Where(o=>o.CustomerId==p.Id()).Include(o=>o.Items).OrderByDescending(o=>o.Created).ToListAsync(ct));
        customer.MapGet("/orders/{id:guid}",async(Guid id,ClaimsPrincipal p,SupportDb db,CancellationToken ct)=>
            await db.Orders.Include(o=>o.Items).SingleOrDefaultAsync(o=>o.Id==id&&o.CustomerId==p.Id(),ct) is {} order
                ? Results.Ok(order):Results.NotFound());
        customer.MapPost("/tickets",async(NewTicket input,ClaimsPrincipal p,SupportDb db,CancellationToken ct)=>{
            if(!Rules.Text(input.Title,120)||!Rules.Text(input.Description,2000))return Results.BadRequest();
            return await Create(db,new Ticket{CustomerId=p.Id(),Title=input.Title.Trim(),Description=input.Description.Trim(),
                Priority="Normal",Category="Other"},ct);
        }).RequireRateLimiting("bounded");
        customer.MapPost("/ticket-drafts/{id:guid}/{decision}",Decide);
        var queue=app.MapGroup("/api/tickets").RequireAuthorization(a=>a.RequireRole("Customer","SupportEmployee"));
        queue.MapGet("/",async(ClaimsPrincipal p,SupportDb db,CancellationToken ct)=>
            await Visible(db,p).OrderByDescending(t=>t.Created).Select(t=>new {t.Id,t.Title,t.Status,t.Priority,t.Created}).ToListAsync(ct));
        queue.MapGet("/{id:guid}",Detail);
        queue.MapPost("/{id:guid}/{action}",Edit).RequireRateLimiting("bounded");
    }

    static async Task<IResult> Create(SupportDb db,Ticket ticket,CancellationToken ct)
    {
        db.Tickets.Add(ticket);
        db.Outbox.Add(new(){TicketId=ticket.Id,Kind="Created"});
        await db.SaveChangesAsync(ct);
        return Results.Ok(new {ticket.Id});
    }

    static async Task<IResult> Decide(Guid id,string decision,ClaimsPrincipal p,SupportDb db,CancellationToken ct)
    {
        if(decision is not ("confirm" or "reject"))return Results.NotFound();
        var uid=p.Id();
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        // Serialize decisions for one draft, including concurrent retries.
        var d=await db.Drafts.FromSqlInterpolated($"SELECT * FROM [Drafts] WITH (UPDLOCK) WHERE Id={id} AND CustomerId={uid}")
            .SingleOrDefaultAsync(ct);
        if(d==null)return Results.NotFound();
        if(d.State=="Confirmed"&&decision=="confirm")
            return Results.Ok(await db.Tickets.Where(t=>t.DraftId==id&&t.CustomerId==uid).Select(t=>new {t.Id}).SingleAsync(ct));
        if(!d.CanDecide(DateTime.UtcNow))return Results.Conflict();
        if(decision=="reject"){
            d.State="Cancelled";
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return Results.NoContent();
        }
        if(!Rules.Category(d.Category)||!Rules.Priority(d.Priority)||!Rules.Text(d.Title,120)||!Rules.Text(d.Description,2000)
            ||!await db.Conversations.AnyAsync(c=>c.Id==d.ConversationId&&c.CustomerId==uid,ct)
            ||(d.OrderId!=null&&!await db.Orders.AnyAsync(o=>o.Id==d.OrderId&&o.CustomerId==uid,ct)))return Results.Conflict();
        d.State="Confirmed";
        var result=await Create(db,new(){CustomerId=uid,DraftId=id,OrderId=d.OrderId,Title=d.Title,
            Description=d.Description,Category=d.Category,Priority=d.Priority},ct);
        await tx.CommitAsync(ct);
        return result;
    }

    static async Task<IResult> Detail(Guid id,ClaimsPrincipal p,SupportDb db,CancellationToken ct)
    {
        var t=await Visible(db,p).SingleOrDefaultAsync(t=>t.Id==id,ct);
        if(t==null)return Results.NotFound();
        var comments=await db.Comments.Where(c=>c.TicketId==id).OrderBy(c=>c.Created).Select(c=>new {c.Body,c.Created}).ToListAsync(ct);
        List<Turn> conversation=[];
        if(t.AssigneeId==p.Id()&&t.DraftId!=null&&p.IsInRole("SupportEmployee"))
            conversation=await (from m in db.Messages join d in db.Drafts on m.ConversationId equals d.ConversationId
                where d.Id==t.DraftId&&d.CustomerId==t.CustomerId&&m.Created<=t.Created
                orderby m.Created select new Turn(m.Role,m.Content)).ToListAsync(ct);
        return Results.Ok(new {t.Id,t.Title,t.Description,t.Created,t.Status,t.AssigneeId,t.Priority,t.Category,t.Version,comments,conversation});
    }

    static async Task<IResult> Edit(Guid id,string action,EditTicket input,ClaimsPrincipal p,SupportDb db,CancellationToken ct)
    {
        var t=await Visible(db,p).SingleOrDefaultAsync(t=>t.Id==id,ct);
        if(t==null)return Results.NotFound();
        var staff=p.IsInRole("SupportEmployee");
        if(!staff&&action!="comments"||staff&&t.AssigneeId!=p.Id()&&action!="claim")return Results.Forbid();
        if(input.Version!=Convert.ToBase64String(t.Version))return Results.Conflict();
        var v=input.Value;
        switch(action){
            case "claim" when t.AssigneeId==null&&v=="self": t.AssigneeId=p.Id();break;
            case "priority" when Rules.Priority(v)&&t.Status!="Closed": t.Priority=v;break;
            case "category" when Rules.Category(v)&&t.Status!="Closed": t.Category=v;break;
            case "status" when t.CanMove(v):
                t.Status=v;
                db.Outbox.Add(new(){TicketId=id,Kind=v});
                break;
            case "comments" when Rules.Text(v,1500)&&t.Status!="Closed":
                db.Entry(t).Property(x=>x.Status).IsModified=true;
                db.Comments.Add(new(){TicketId=id,AuthorId=p.Id(),Body=v.Trim()});break;
            default:return Results.BadRequest();
        }
        try{await db.SaveChangesAsync(ct);}
        catch(DbUpdateConcurrencyException){return Results.Conflict();}
        return Results.NoContent();
    }
}
