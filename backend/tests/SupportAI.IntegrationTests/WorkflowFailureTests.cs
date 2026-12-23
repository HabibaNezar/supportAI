using SupportAI.Application;
using SupportAI.Infrastructure;

public class WorkflowFailureTests
{
    private sealed class Handler(int status):HttpMessageHandler
    {
        public int Requests;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {
            Requests++;
            ct.ThrowIfCancellationRequested();
            if(status==0)throw new TaskCanceledException();
            if(status==-1)throw new HttpRequestException();
            return Task.FromResult(new HttpResponseMessage((System.Net.HttpStatusCode)status){Content=new StringContent("malformed")});
        }
    }

    [Theory]
    [InlineData(429,AgentFailure.WorkflowHttp)]
    [InlineData(500,AgentFailure.WorkflowHttp)]
    [InlineData(200,AgentFailure.InvalidContract)]
    [InlineData(0,AgentFailure.Deadline)]
    [InlineData(-1,AgentFailure.Transport)]
    public async Task IdentifiesFailureWithoutReplaying(int status,AgentFailure reason)
    {
        var handler=new Handler(status);
        using var client=new HttpClient(handler){BaseAddress=new("http://localhost/")};
        var error=await Assert.ThrowsAsync<AgentUnavailable>(()=>new WorkflowClient(client)
            .ReplyAsync(new(Guid.NewGuid(),Guid.NewGuid(),"Synthetic",[]),"fixture",default));
        Assert.Equal(reason,error.Reason);
        Assert.Equal(status>=400?(int?)status:null,error.WorkflowStatus);
        Assert.Equal(1,handler.Requests);
    }
    [Fact]
    public async Task CallerCancellationIsNotAWorkflowTimeout()
    {
        using var client=new HttpClient(new Handler(0)){BaseAddress=new("http://localhost/")};
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>new WorkflowClient(client)
            .ReplyAsync(new(Guid.NewGuid(),Guid.NewGuid(),"Synthetic",[]),"fixture",new CancellationToken(true)));
    }
}
