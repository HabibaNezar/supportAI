namespace SupportAI.Application;

public record Turn(string Role, string Content);
public record AgentRequest(Guid RequestId, Guid ConversationId, string Message, Turn[] Context);
public record Citation(Guid DocumentId,int Version,string ChunkId,string Section,int? Page);
public record AgentReply(Guid RequestId,string Answer,Citation[] Citations,object? PendingAction,string? Error);
public interface IAgentService
{
    Task<AgentReply> ReplyAsync(AgentRequest request,string capability,CancellationToken token);
}
public enum AgentFailure { InvalidContract, WorkflowHttp, Deadline, Transport, RetiredSource }
public sealed class AgentUnavailable(AgentFailure reason=AgentFailure.InvalidContract,int? status=null) : Exception
{
    public AgentFailure Reason { get; }=reason;
    public int? WorkflowStatus { get; }=status;
}
public static class Rules
{
    public static (string Answer,bool Unsupported) Normalize(string answer)
    {
        const string marker="[NO_EVIDENCE]";
        var text=answer.Trim();
        if(!text.StartsWith(marker,StringComparison.Ordinal))return (text,false);
        var remainder=text[marker.Length..].Trim();
        return (remainder.Length==0?"I could not verify this policy. Please contact support.":remainder,true);
    }
    public static bool Text(string? value,int max) => !string.IsNullOrWhiteSpace(value) && value.Length<=max;
    public static bool Valid(AgentReply? reply,Guid expected) => reply is { Error:null, PendingAction:null, Citations.Length:0 } &&
        reply.RequestId==expected && Text(reply.Answer,1600);
    public static bool Category(string? value) => value is "Delivery" or "Returns" or "Product" or "Other";
    public static bool Priority(string? value) => value is "Low" or "Normal" or "High";
}
