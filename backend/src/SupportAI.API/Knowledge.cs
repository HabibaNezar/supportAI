using System.Security.Cryptography;
using System.Text.RegularExpressions;

public static class Knowledge
{
    public static string Storage => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SupportAI","policies");
    public static string FilePath(Guid id)=>Path.Combine(Storage,id.ToString("N")+".pdf");
    public static void MapKnowledge(this WebApplication app)
    {
        var group=app.MapGroup("/api/documents").RequireAuthorization(p=>p.RequireRole("Admin"));
        group.MapGet("/",async(SupportDb db,CancellationToken ct)=>await db.Documents.Where(x=>x.State!="Deleted")
            .OrderByDescending(x=>x.Created).ToListAsync(ct));
        group.MapPost("/",Upload).RequireRateLimiting("bounded");
        group.MapPost("/{id:guid}/{action}",Change);
        group.MapDelete("/{id:guid}",async(Guid id,SupportDb db,CancellationToken ct)=>await Change(id,"delete",db,ct));
    }
    static async Task<IResult> Upload(HttpRequest request,SupportDb db,CancellationToken ct)
    {
        if(!request.HasFormContentType||request.ContentLength is null or > 5_100_000)return Results.BadRequest();
        var form=await request.ReadFormAsync(ct);
        var file=form.Files.GetFile("file");
        if(file==null||form.Files.Count!=1||file.Length is < 16 or > 5_000_000||file.ContentType!="application/pdf"
            ||!Regex.IsMatch(file.FileName,@"\A[A-Za-z0-9][A-Za-z0-9 _-]{0,140}\.[pP][dD][fF]\z"))return Results.BadRequest();
        using var stream=new MemoryStream();
        await file.CopyToAsync(stream,ct);
        var bytes=stream.ToArray();
        if(!bytes.AsSpan().StartsWith("%PDF-"u8)||bytes.AsSpan(Math.Max(0,bytes.Length-1024)).IndexOf("%%EOF"u8)<0)return Results.BadRequest();
        var name=file.FileName;
        var version=await db.Documents.Where(d=>d.Name==name).MaxAsync(d=>(int?)d.Version,ct)??0;
        var doc=new KnowledgeDocument{Name=name,Version=version+1,Checksum=Convert.ToHexString(SHA256.HashData(bytes))};
        var job=new IndexingJob{DocumentId=doc.Id};
        Directory.CreateDirectory(Storage);
        await File.WriteAllBytesAsync(FilePath(doc.Id),bytes,ct);
        db.AddRange(doc,job);
        try{await db.SaveChangesAsync(ct);}
        catch(DbUpdateException){File.Delete(FilePath(doc.Id));return Results.Conflict();}
        return Results.Accepted(value:new {doc.Id,jobId=job.Id});
    }
    static async Task<IResult> Change(Guid id,string action,SupportDb db,CancellationToken ct)
    {
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);
        var d=await db.Documents.SingleOrDefaultAsync(x=>x.Id==id,ct);
        if(d==null||d.State=="Deleted")return Results.NotFound();
        switch(action)
        {
            case "activate" when d.State=="Indexed":
                await db.Documents.Where(x=>x.Name==d.Name&&x.Active&&x.Id!=id).ExecuteUpdateAsync(p=>p.SetProperty(x=>x.Active,false),ct);
                d.Active=true;break;
            case "retire" when d.State=="Indexed":d.Active=false;break;
            case "retry" when d.State=="Failed":
                d.State="Pending";db.Jobs.Add(new(){DocumentId=id});break;
            case "delete" when d.State!="Indexing":
                d.Active=false;d.State="Deleting";break;
            default:return Results.Conflict();
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Results.NoContent();
    }
}
