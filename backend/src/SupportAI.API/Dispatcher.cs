using System.Security.Cryptography;

public record Notice(Guid EventId);
public record Failure(string Workflow,string ExecutionId);
public sealed class Dispatcher(IServiceScopeFactory scopes,ILogger<Dispatcher> logger):BackgroundService
{
    public static void MapCallbacks(WebApplication app)
    {
        app.MapPost("/internal/notifications",async(Notice input,HttpContext ctx,IConfiguration config,SupportDb db,CancellationToken ct)=>{
            if(!AgentTools.Trusted(ctx,config))return Results.Unauthorized();
            var e=await db.Outbox.SingleOrDefaultAsync(x=>x.Id==input.EventId,ct);
            if(e==null||e.State is not ("Processing" or "Delivered"))return Results.NotFound();
            var directory=Path.Combine(Knowledge.Storage,"..","mail");
            Directory.CreateDirectory(directory);
            var path=Path.Combine(directory,e.Id.ToString("N")+".eml");
            if(!File.Exists(path)){
                var temp=path+"."+Guid.NewGuid().ToString("N");
                await File.WriteAllTextAsync(temp,$"To: demo@supportai.test\r\nFrom: care@supportai.test\r\nSubject: Ticket {e.Kind}\r\nMessage-ID: <{e.Id}@supportai.test>\r\n\r\nTicket {e.TicketId} update: {e.Kind}.\r\n",ct);
                try{File.Move(temp,path);}
                catch(IOException) when(File.Exists(path)){File.Delete(temp);}
            }
            return Results.Ok(new {eventId=e.Id});
        });
        app.MapPost("/internal/errors",(Failure input,HttpContext ctx,IConfiguration config)=>{
            if(!AgentTools.Trusted(ctx,config))return Results.Unauthorized();
            if(!Rules.Text(input.Workflow,80)||!input.Workflow.StartsWith("SupportAI - ")||!long.TryParse(input.ExecutionId,out var id))
                return Results.BadRequest();
            app.Logger.LogWarning("SupportAI workflow failure {Workflow} execution {Id}",input.Workflow.ReplaceLineEndings(" "),id);
            return Results.Ok(new {recorded=true});
        });
    }
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while(!ct.IsCancellationRequested){
            try{
                await using var scope=scopes.CreateAsyncScope();
                var sp=scope.ServiceProvider;
                var db=sp.GetRequiredService<SupportDb>();
                await Notify(db,sp.GetRequiredService<IHttpClientFactory>().CreateClient("flows"),ct);
                await ProcessDocument(db,sp.GetRequiredService<PolicyIndex>(),ct);
            }
            catch(Exception ex) when(!ct.IsCancellationRequested){logger.LogWarning("Worker failure {Type}",ex.GetType().Name);}
            await Task.Delay(5000,ct);
        }
    }

    async Task Notify(SupportDb db,HttpClient client,CancellationToken ct)
    {
        var now=DateTime.UtcNow;
        var e=await db.Outbox.Where(x=>x.State=="Pending"||x.State=="Retry"&&x.Updated<now.AddSeconds(-20)
            ||x.State=="Processing"&&x.Updated<now.AddMinutes(-3)).OrderBy(x=>x.Created).FirstOrDefaultAsync(ct);
        if(e==null)return;
        e.State="Processing";e.Updated=now;e.Attempts++;
        await db.SaveChangesAsync(ct);
        try{
            using var response=await client.PostAsJsonAsync("notify",new Notice(e.Id),ct);
            response.EnsureSuccessStatusCode();
            if((await response.Content.ReadFromJsonAsync<Notice>(ct))?.EventId!=e.Id)throw new InvalidDataException();
            e.State="Delivered";
        }
        catch(Exception ex) when(!ct.IsCancellationRequested){
            e.State=e.Attempts<3?"Retry":"Unknown";
            logger.LogWarning("Local notification {Id} {State} {Type}",e.Id,e.State,ex.GetType().Name);
        }
        e.Updated=DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
    }
    async Task ProcessDocument(SupportDb db,PolicyIndex index,CancellationToken ct)
    {
        var d=await db.Documents.FirstOrDefaultAsync(x=>x.State=="Deleting",ct);
        if(d!=null){
            await index.Purge(d.Id,ct);
            File.Delete(Knowledge.FilePath(d.Id));
            d.State="Deleted";
            await db.Jobs.Where(x=>x.DocumentId==d.Id&&x.State=="Pending").ExecuteUpdateAsync(p=>p.SetProperty(x=>x.State,"Cancelled"),ct);
            await db.SaveChangesAsync(ct);
            return;
        }
        var cutoff=DateTime.UtcNow.AddMinutes(-12);
        var job=await db.Jobs.Where(x=>x.State=="Pending"||x.State=="Running"&&x.Updated<cutoff).OrderBy(x=>x.Created).FirstOrDefaultAsync(ct);
        if(job==null)return;
        d=await db.Documents.SingleAsync(x=>x.Id==job.DocumentId,ct);
        if(await db.Documents.Where(x=>x.Id==d.Id&&(x.State=="Pending"||x.State=="Indexing"))
            .ExecuteUpdateAsync(p=>p.SetProperty(x=>x.State,"Indexing"),ct)==0)return;
        job.Attempts++;job.State="Running";job.Updated=DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        try{
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromMinutes(10));
            var bytes=await File.ReadAllBytesAsync(Knowledge.FilePath(d.Id),ct);
            if(Convert.ToHexString(SHA256.HashData(bytes))!=d.Checksum)throw new InvalidDataException();
            await index.Index(d,bytes,timeout.Token);
            d.State="Indexed";job.State="Succeeded";
        }
        catch(Exception ex) when(!ct.IsCancellationRequested){
            d.State=job.State="Failed";job.Error=ex.GetType().Name;
            logger.LogWarning("Index job {Id} failed {Type}",job.Id,job.Error);
        }
        job.Updated=DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
    }
}
