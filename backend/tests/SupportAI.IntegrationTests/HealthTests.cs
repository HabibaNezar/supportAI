using Microsoft.AspNetCore.Hosting;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SupportAI.Application;

public class HealthTests
{
    private sealed class Stub(bool available) : IReadinessProbe
    {
        public Task<Readiness> CheckAsync(CancellationToken token) =>
            Task.FromResult(new Readiness(true, available, true));
    }

    [Theory]
    [InlineData(true, 200)]
    [InlineData(false, 503)]
    public async Task ReadinessReflectsDependencyWhileApiStaysLive(bool available, int code)
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => services.AddSingleton<IReadinessProbe>(new Stub(available))));
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", "http://localhost:4200");
        var response = await client.GetAsync("/health/ready");
        Assert.Equal(code, (int)response.StatusCode);
        Assert.True(response.Headers.Contains("X-Correlation-ID"));
        Assert.Equal("http://localhost:4200", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Equal(new Readiness(true, available, true), await response.Content.ReadFromJsonAsync<Readiness>());
        Assert.True((await client.GetAsync("/health/live")).IsSuccessStatusCode);
    }
}
