namespace SupportAI.Domain;

public abstract class Record
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime Created { get; set; } = DateTime.UtcNow;
}
public abstract class Owned : Record
{
    public required string CustomerId { get; set; }
}
public class Order : Owned
{
    public required string Number { get; set; }
    public required string Status { get; set; }
    public DateTime Expected { get; set; }
    public List<OrderItem> Items { get; set; } = [];
}
public class OrderItem : Record
{
    public Guid OrderId { get; set; }
    public required string Product { get; set; }
    public int Quantity { get; set; }
}
public class Conversation : Owned
{
    public required string Title { get; set; }
}
public class Message : Record
{
    public Guid ConversationId { get; set; }
    public required string Role { get; set; }
    public required string Content { get; set; }
    public Guid RequestId { get; set; }
    public string Evidence { get; set; } = "[]";
}
public class TicketDraft : Owned
{
    public Guid ConversationId { get; set; }
    public Guid RequestId { get; set; }
    public required string Title { get; set; }
    public required string Description { get; set; }
    public required string Category { get; set; }
    public required string Priority { get; set; }
    public Guid? OrderId { get; set; }
    public DateTime Expires { get; set; } = DateTime.UtcNow.AddMinutes(30);
    public string State { get; set; } = "Pending";
    public bool CanDecide(DateTime now) => State == "Pending" && now < Expires;
}
public class Ticket : Owned
{
    public Guid? DraftId { get; set; }
    public Guid? OrderId { get; set; }
    public string? AssigneeId { get; set; }
    public required string Title { get; set; }
    public required string Description { get; set; }
    public required string Category { get; set; }
    public required string Priority { get; set; }
    public string Status { get; set; } = "Open";
    public byte[] Version { get; set; } = [];
    public bool CanMove(string next) => (Status,next) is ("Open","InProgress") or ("InProgress","Resolved") or ("Resolved","Closed" or "InProgress");
}
public class TicketComment : Record
{
    public Guid TicketId { get; set; }
    public required string AuthorId { get; set; }
    public required string Body { get; set; }
}
public class KnowledgeDocument : Record
{
    public required string Name { get; set; }
    public int Version { get; set; }
    public required string Checksum { get; set; }
    public string State { get; set; } = "Pending";
    public bool Active { get; set; }
}
public class IndexingJob : Record
{
    public Guid DocumentId { get; set; }
    public int Attempts { get; set; }
    public string State { get; set; } = "Pending";
    public DateTime Updated { get; set; } = DateTime.UtcNow;
    public string? Error { get; set; }
}
public class AgentActionLog : Record
{
    public Guid RequestId { get; set; }
    public Guid ConversationId { get; set; }
    public required string Tool { get; set; }
    public bool Success { get; set; }
    public int DurationMs { get; set; }
}
public class OutboxEvent : Record
{
    public Guid TicketId { get; set; }
    public required string Kind { get; set; }
    public string State { get; set; } = "Pending";
    public int Attempts { get; set; }
    public DateTime Updated { get; set; } = DateTime.UtcNow;
}
