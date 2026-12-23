using System.Net.Http.Json;
using System.Text.Json;
using SupportAI.Application;
using SupportAI.Domain;

namespace SupportAI.Infrastructure;

public sealed class PolicyIndex(HttpClient flows,HttpClient vectors)
{
    const string Root="http://127.0.0.1:6333/collections/supportai_orbit_v1";
    static async Task<JsonElement> Read(HttpResponseMessage response,CancellationToken ct)
    {
        using(response){
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        }
    }
    async Task<float[]> Embed(string text,CancellationToken ct)
    {
        var result=await Read(await flows.PostAsJsonAsync("embed",new {text},ct),ct);
        var vector=result.GetProperty("embedding").GetProperty("values").Deserialize<float[]>();
        return vector is {Length:768}?vector:throw new InvalidDataException();
    }
    public async Task Purge(Guid id,CancellationToken ct)
    {
        using var status=await vectors.GetAsync(Root,ct);
        if(status.StatusCode==System.Net.HttpStatusCode.NotFound)return;
        status.EnsureSuccessStatusCode();
        await Read(await vectors.PostAsJsonAsync(Root+"/points/delete?wait=true",new {
            filter=new {must=new[]{new {key="document",match=new {value=id}}}}},ct),ct);
    }
    public async Task Index(KnowledgeDocument doc,byte[] data,CancellationToken ct)
    {
        using var form=new MultipartFormDataContent();
        var pdf=new ByteArrayContent(data);
        pdf.Headers.ContentType=new("application/pdf");
        form.Add(pdf,"data","policy.pdf");
        var output=await Read(await flows.PostAsync("ingest",form,ct),ct);
        var text=output.GetProperty("text");
        var pages=text.ValueKind==JsonValueKind.Array?text.Deserialize<string[]>()!:[text.GetString()!];
        if(pages.Length>50||pages.Sum(p=>p.Length)>32000)throw new InvalidDataException();
        using var status=await vectors.GetAsync(Root,ct);
        if(status.StatusCode==System.Net.HttpStatusCode.NotFound)
            await Read(await vectors.PutAsJsonAsync(Root,new {vectors=new {size=768,distance="Cosine"}},ct),ct);
        else status.EnsureSuccessStatusCode();
        await Purge(doc.Id,ct);
        var points=new List<object>();
        for(var i=0;i<pages.Length;i++){
            var page=pages[i].Trim();
            for(var start=0;start<page.Length;start+=850){
                var chunk=page.Substring(start,Math.Min(1000,page.Length-start));
                if(points.Count>=40)throw new InvalidDataException();
                var id=Guid.NewGuid();
                points.Add(new {id,vector=await Embed("title: "+doc.Name+" | text: "+chunk,ct),
                    payload=new {document=doc.Id,version=doc.Version,chunk,page=text.ValueKind==JsonValueKind.Array?(int?)i+1:null}});
                if(start+1000>=page.Length)break;
            }
        }
        if(points.Count==0)throw new InvalidDataException();
        await Read(await vectors.PutAsJsonAsync(Root+"/points?wait=true",new {points},ct),ct);
    }
    public async Task<List<(Citation Source,string Text)>> Find(string question,List<KnowledgeDocument> active,CancellationToken ct)
    {
        List<(Citation,string)> results=[];
        if(active.Count==0)return results;
        var body=new {query=await Embed("task: search result | query: "+question,ct),limit=1,with_payload=true,score_threshold=0.55,
            filter=new {must=new[]{new {key="document",match=new {any=active.Select(x=>x.Id).ToArray()}}}}};
        var output=await Read(await vectors.PostAsJsonAsync(Root+"/points/query",body,ct),ct);
        foreach(var hit in output.GetProperty("result").GetProperty("points").EnumerateArray()){
            var p=hit.GetProperty("payload");
            var d=active.Single(x=>x.Id==p.GetProperty("document").GetGuid()&&x.Version==p.GetProperty("version").GetInt32());
            results.Add((new(d.Id,d.Version,hit.GetProperty("id").GetString()!,d.Name,p.GetProperty("page").Deserialize<int?>()),p.GetProperty("chunk").GetString()!));
        }
        return results;
    }
}
