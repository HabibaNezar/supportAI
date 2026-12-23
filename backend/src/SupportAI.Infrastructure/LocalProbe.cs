using Microsoft.Data.SqlClient;
using SupportAI.Application;

namespace SupportAI.Infrastructure;

public sealed class LocalProbe(HttpClient http, string connectionString) : IReadinessProbe
{
    public async Task<Readiness> CheckAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        var sql = CheckSql(timeout.Token);
        var n8n = CheckHttp("http://127.0.0.1:5678/healthz/readiness", timeout.Token);
        var qdrant = CheckHttp("http://127.0.0.1:6333/readyz", timeout.Token);
        await Task.WhenAll(sql, n8n, qdrant);
        cancellationToken.ThrowIfCancellationRequested();
        return new(await sql, await n8n, await qdrant);
    }

    private async Task<bool> CheckSql(CancellationToken token)
    {
        try
        {
            await using var db = new SqlConnection(connectionString);
            await db.OpenAsync(token);
            await using var query = new SqlCommand("SELECT 1", db);
            return await query.ExecuteScalarAsync(token) is 1;
        }
        catch (Exception e) when (e is SqlException or OperationCanceledException or InvalidOperationException)
        {
            return false;
        }
    }

    private async Task<bool> CheckHttp(string url, CancellationToken token)
    {
        try
        {
            using var response = await http.GetAsync(url, token);
            return response.StatusCode == System.Net.HttpStatusCode.OK;
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException)
        {
            return false;
        }
    }
}
