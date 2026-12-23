using SupportAI.Application;
using SupportAI.Domain;

public class BusinessTests
{
    [Fact]
    public void AbstentionCanOnlySuppressSources()
    {
        Assert.Equal(("No warranty information",true),Rules.Normalize(" [NO_EVIDENCE] No warranty information"));
        Assert.Equal(("Confirmed",false),Rules.Normalize("Confirmed"));
        Assert.NotEmpty(Rules.Normalize("[NO_EVIDENCE]").Answer);
    }
    [Theory]
    [InlineData("Open","Resolved",false)]
    [InlineData("Open","InProgress",true)]
    [InlineData("InProgress","Resolved",true)]
    [InlineData("Resolved","Closed",true)]
    [InlineData("Closed","Open",false)]
    public void Transition(string status,string next,bool expected)
    {
        var ticket=new Ticket{CustomerId="a",Title="Delay",Description="Late",Category="Delivery",Priority="Normal",Status=status};
        Assert.Equal(expected,ticket.CanMove(next));
    }

    [Fact]
    public void RequiresPendingUnexpiredDraft()
    {
        var draft=new TicketDraft{CustomerId="a",Title="Delay",Description="Late",Category="Delivery",Priority="Normal"};
        Assert.True(draft.CanDecide(draft.Expires.AddSeconds(-1)));
        Assert.False(draft.CanDecide(draft.Expires));
        draft.State="Cancelled";
        Assert.False(draft.CanDecide(draft.Expires.AddSeconds(-1)));
    }

    [Fact]
    public void OnlyBackendMaySupplyEvidenceAndActions()
    {
        var id=Guid.NewGuid();
        var reply=new AgentReply(id,"Hello",[],null,null);
        Assert.True(Rules.Valid(reply,id));
        Assert.False(Rules.Valid(reply,Guid.NewGuid()));
        Assert.False(Rules.Valid(reply with {PendingAction="confirm"},id));
        Assert.False(Rules.Valid(reply with {Citations=[new(id,1,"fake","Returns",1)]},id));
        Assert.False(Rules.Valid(reply with {Answer=" "},id));
    }
}
