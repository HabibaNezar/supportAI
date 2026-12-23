# SupportAI logical data model

Foundation migration uses SQL Server Identity tables for users and membership. Domain IDs are generated in .NET. Timestamps are UTC. Message.Evidence stores JSON references. Document ownership is administrative, with no uploader FK in this revision. See SupportDb.cs for physical constraints.

```mermaid
erDiagram
    ApplicationUser ||--o{ Order : places
    Order ||--|{ OrderItem : contains
    ApplicationUser ||--o{ Conversation : owns
    Conversation ||--o{ Message : contains
    Conversation ||--o{ TicketDraft : provides_context
    ApplicationUser ||--o{ TicketDraft : owns
    Order o|--o{ TicketDraft : concerns
    TicketDraft o|--o| Ticket : creates
    ApplicationUser ||--o{ Ticket : owns
    ApplicationUser o|--o{ Ticket : assigned_employee
    Order o|--o{ Ticket : concerns
    Ticket ||--o{ TicketComment : contains
    ApplicationUser ||--o{ TicketComment : writes
    Ticket ||--o{ OutboxEvent : emits
    KnowledgeDocument ||--o{ IndexingJob : schedules
    Conversation ||--o{ AgentActionLog : records
```

## Design targets and transitions

The diagram shows relationships in Foundation. The following transition list is the broader design. Archival, order mutations and background draft expiration are not implemented. Draft expiry is enforced on read and decision. Document versions are grouped by filename. Ticket concurrency uses a row version, while draft confirmation uses an update lock and unique ticket FK.

- Orders have a unique public number and an indexed customer ID. Seeded orders move from Placed to Shipped to Delivered, or from Placed to Cancelled. Agent access is read-only.
- Conversations move from Open to Archived. Index messages by conversation, timestamp and ID. Store verified document version and chunk references with the answer.
- Drafts move from Pending to Confirmed, Expired or Cancelled. Check owner, order, conversation, expiration and concurrency token before confirmation. A unique filtered Ticket.DraftId enforces at most one ticket per non-null draft. Commit the ticket, draft transition and outbox row together.
- Tickets move from Open to InProgress to Resolved to Closed. Escalation changes assignment and priority under backend policy. An authorized employee may reopen Resolved to InProgress. Use a row version and index owner, assignee and status.
- Documents have a unique logical document ID and version pair, checksum and controlled storage reference. Uploaded → Indexing → Indexed or Failed. Retry Failed via a new job. Only an approved indexed version may become active. Retire the old version on promotion. Deletion immediately blocks retrieval before asynchronous purge. Index jobs move from Pending to Running to Succeeded or Failed.
- Outbox events use a unique event ID. Pending → Processing → Delivered, Failed or Unknown. Retry known failures within limits. Reconcile unknown delivery before retry. Agent logs record correlation ID, tool, outcome and elapsed time without raw payloads.
