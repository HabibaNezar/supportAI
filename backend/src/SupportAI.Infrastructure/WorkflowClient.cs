using System.Net.Http.Json;
using System.Text.Json;
using SupportAI.Application;
namespace SupportAI.Infrastructure;

public sealed class WorkflowClient(HttpClient http) : IAgentService
{
    public async Task<AgentReply> ReplyAsync(AgentRequest request,string capability,CancellationToken token)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post,"chat") { Content=JsonContent.Create(request) };
        message.Headers.Add("X-SupportAI-Delegation", capability);
        try
        {
            using var response = await http.SendAsync(message,token);
            if (!response.IsSuccessStatusCode)
                throw new AgentUnavailable(AgentFailure.WorkflowHttp,(int)response.StatusCode);
            var result = await response.Content.ReadFromJsonAsync<AgentReply>(token);
            if (!Rules.Valid(result,request.RequestId)) throw new AgentUnavailable();
            return result!;
        }
        catch(OperationCanceledException) when(!token.IsCancellationRequested)
        { throw new AgentUnavailable(AgentFailure.Deadline); }
        catch(HttpRequestException) when(!token.IsCancellationRequested)
        { throw new AgentUnavailable(AgentFailure.Transport); }
        catch(JsonException) { throw new AgentUnavailable(); }
    }
}
