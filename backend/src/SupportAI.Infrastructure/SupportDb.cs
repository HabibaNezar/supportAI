using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SupportAI.Domain;

namespace SupportAI.Infrastructure;

public class ApplicationUser : IdentityUser
{
    public string DisplayName { get; set; } = "";
}
public sealed class SupportDb(DbContextOptions<SupportDb> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketComment> Comments => Set<TicketComment>();
    public DbSet<TicketDraft> Drafts => Set<TicketDraft>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<KnowledgeDocument> Documents => Set<KnowledgeDocument>();
    public DbSet<IndexingJob> Jobs => Set<IndexingJob>();
    public DbSet<AgentActionLog> Actions => Set<AgentActionLog>();
    public DbSet<OutboxEvent> Outbox => Set<OutboxEvent>();

    protected override void OnModelCreating(ModelBuilder m)
    {
        base.OnModelCreating(m);
        void Owner<T>() where T : Owned => m.Entity<T>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x=>x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        Owner<Order>(); Owner<Conversation>(); Owner<Ticket>(); Owner<TicketDraft>();
        m.Entity<Order>().HasIndex(x=>x.Number).IsUnique();
        m.Entity<Message>().HasOne<Conversation>().WithMany().HasForeignKey(x=>x.ConversationId);
        m.Entity<Message>().HasIndex(x=>new { x.ConversationId,x.Created });
        m.Entity<Ticket>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x=>x.AssigneeId);
        m.Entity<Ticket>().HasOne<Order>().WithMany().HasForeignKey(x=>x.OrderId);
        m.Entity<Ticket>().HasOne<TicketDraft>().WithOne().HasForeignKey<Ticket>(x=>x.DraftId);
        m.Entity<Ticket>().Property(x=>x.Version).IsRowVersion();
        m.Entity<TicketDraft>().HasOne<Conversation>().WithMany().HasForeignKey(x=>x.ConversationId);
        m.Entity<TicketDraft>().HasOne<Order>().WithMany().HasForeignKey(x=>x.OrderId);
        m.Entity<TicketDraft>().HasIndex(x=>x.RequestId).IsUnique();
        m.Entity<TicketComment>().HasOne<Ticket>().WithMany().HasForeignKey(x=>x.TicketId);
        m.Entity<TicketComment>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x=>x.AuthorId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<AgentActionLog>().HasOne<Conversation>().WithMany().HasForeignKey(x=>x.ConversationId);
        m.Entity<KnowledgeDocument>().Property(x=>x.Name).HasMaxLength(160);
        m.Entity<KnowledgeDocument>().HasIndex(x=>new {x.Name,x.Version}).IsUnique();
        m.Entity<KnowledgeDocument>().HasIndex(x=>x.Name).IsUnique().HasFilter("[Active] = 1");
        m.Entity<IndexingJob>().HasOne<KnowledgeDocument>().WithMany().HasForeignKey(x=>x.DocumentId);
        m.Entity<OutboxEvent>().HasOne<Ticket>().WithMany().HasForeignKey(x=>x.TicketId);
    }
}
