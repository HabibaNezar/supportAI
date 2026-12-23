using Microsoft.AspNetCore.Mvc.Testing;

public class AccessTests
{
    [Fact]
    public async Task AnonymousAndInvalidBearerCannotReadBusinessData()
    {
        using var factory=new WebApplicationFactory<Program>();
        using var client=factory.CreateClient();
        foreach(var path in new[]{"orders","tickets","chat/conversations","admin/users","admin/overview"})
            Assert.Equal(401,(int)(await client.GetAsync("/api/"+path)).StatusCode);
        client.DefaultRequestHeaders.Authorization=new("Bearer","invalid");
        Assert.Equal(401,(int)(await client.GetAsync("/api/orders")).StatusCode);
    }

    [Fact]
    public void CapabilityIsTemporary()
    {
        var grants=new Grants();
        var g=new Grant("owner",Guid.NewGuid(),Guid.NewGuid(),DateTime.UtcNow.AddMinutes(1));
        var key=grants.Issue(g);
        Assert.Same(g,grants.Resolve(key));
        Assert.Null(grants.Resolve(key+"0"));
        grants.Revoke(key);
        Assert.Null(grants.Resolve(key));
        Assert.Null(grants.Resolve(grants.Issue(g with {Expiry=DateTime.UtcNow.AddSeconds(-1)})));
    }
}
