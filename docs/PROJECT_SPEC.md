Current verification is recorded in [acceptance](ACCEPTANCE.md). This file preserves the design and acceptance targets. Implementation differences and observed limits are documented in the verification report.

# SupportAI — product and architecture specification

Status: proposed baseline from the project planning conversation. No implementation is implied. Decisions can be refined with owner approval.

## Product
A customer support web application for a fictional e-commerce company. Customers can ask questions about company policies, retrieve their own order information, and create and track complaints. Human support employees manage tickets; administrators manage documents and system visibility. An AI agent dynamically chooses tools and combines grounded knowledge with live business data. Use synthetic orders and policies; do not build checkout, payments, inventory purchasing or a complete online shop.

## Actors
- Customer: register/login, manage own conversations, view own orders and tickets, chat, confirm ticket draft.
- SupportEmployee: access assigned/authorized tickets and appropriate conversation context, assign according to policy, add comments, resolve cases.
- Admin: manage users/roles and approved policy documents; inspect sanitized operational metrics. Not automatically entitled to unrestricted secrets.
- SupportAI Agent: retrieve knowledge, read scoped business information, prepare structured ticket drafts; no direct database writes or unrestricted access.

## Functional requirements
| ID | Requirement |
|---|---|
| FR-01/02 | Identity, login, registration, backend authorization for roles and resource ownership |
| FR-03/04 | AI chat, persisted conversation history and bounded isolated context |
| FR-05/06 | Upload/list/delete/version PDFs, indexing status, grounded answers with valid source references |
| FR-07 | Seed sample orders and retrieve own order details/status |
| FR-08/09 | Create, list, assign, comment on, update tickets; agent suggests category and priority |
| FR-10 | Escalate unresolved issues to human support through a ticket or explicit handoff |
| FR-11 | Deterministic ticket confirmation/status email notifications, test mode by default |
| FR-12/13 | Basic dashboard, latency/tool success metrics and audit logs of agent-initiated actions |

## Use cases / acceptance
1. Policy question: retrieve approved return policy, answer with citation; if no evidence, say so.
2. Track order: call GetOrderStatus with order identifier; .NET returns current authorized data, not model guesses.
3. Damaged product: collect required information, prepare a ticket draft, display to customer; explicit confirmation via backend endpoint creates ticket exactly once.
4. Multi-step request: check late order, retrieve shipping/compensation policy, compare dates and conditions, explain with evidence; prepare complaint if appropriate. No automatic refunds or compensation promises. Policy-critical eligibility should be checked by backend business rules when implemented.
5. Ticket status: retrieve own ticket and explain state; employees handle resolution.
6. Admin PDF upload: validate, store original, create indexing job, run n8n ingestion, show Indexed/Failed; replace/delete must remove obsolete chunks and prevent stale answers.
7. Email: after successful ticket commit, deterministic outbox/event workflow sends to configured test recipient; retry deduplication and explicit test evidence.

## MVP and non-goals
MVP: roles, Angular chat and portals, chat history, seeded orders, support tickets, document admin, Gemini + Qdrant RAG, safe tools, ticket confirmation, basic audit and test notifications. Single company, single agent. V2 only: Telegram, SignalR, multi-agent, advanced analytics, production email, multi-tenant SaaS, voice, MCP as an application runtime tool. Codex-to-n8n MCP is a development integration in MVP, not part of customer-facing runtime.

## Architecture
Angular -> ASP.NET Core Web API -> n8n authenticated webhook -> AI Agent -> Gemini chat model; agent tools call restricted .NET endpoints or a Qdrant retrieval tool (Gemini embeddings). n8n returns structured results to .NET; .NET validates, persists, then returns UI DTO. Angular does not contact privileged n8n or Qdrant endpoints directly. SQL Server is authoritative for business records; Qdrant is a rebuildable knowledge index. Original PDF storage is controlled by .NET. Persisted SQL conversations are canonical; do not rely solely on transient Simple Memory. Use bounded context and isolate by verified user/conversation. Keep n8n workflow state separate from business schema. Run Angular and ASP.NET Core on Windows. Use Windows Authentication for the dedicated SupportAI_Dev database on localhost (MSSQLSERVER). Compose runs only n8n and Qdrant. Defer Mailpit and use Gemini remote API with user-approved test data only.

Backend projects: SupportAI.API, SupportAI.Application, SupportAI.Domain, SupportAI.Infrastructure, SupportAI.UnitTests, SupportAI.IntegrationTests. Application defines IAgentService, IDocumentIndexer and notification interfaces; infrastructure implements. API may reference Infrastructure for composition. Use feature modules for Identity, Orders, Tickets, Chat, Knowledge, Audit.

Frontend: Angular standalone feature-based components; Angular Material suggested, subject to compatible versions. Pages: login/register, customer AI assistant and history, my orders, my tickets and detail, employee queue/detail, admin knowledge upload/status and basic dashboard. Show citations and pending ticket draft confirmation, robust empty/loading/error UI. No customer-visible raw tool traces or private system prompts.

## Initial relational model
- ApplicationUser (Identity ID, display name, email, roles)
- Order (ID, public order number unique, CustomerId FK, status, placed/expected/actual delivery dates); OrderItem (OrderId, product name, quantity)
- Conversation (ID, CustomerId, timestamps, status); Message (ConversationId, role, content, created time, citation metadata)
- Ticket (ID, CustomerId, optional OrderId, assigned employee FK, title, description, category, priority, status, timestamps); TicketComment (TicketId, AuthorId, content, timestamp)
- TicketDraft (ID, owner/conversation FK, validated fields, expiration, status, resulting TicketId, concurrency token)
- KnowledgeDocument (ID, file reference, safe display name, version, checksum, state, timestamps); IndexingJob (ID, document/version, state, retry count, error summary)
- AgentActionLog (ID, correlation ID, user/conversation, tool, status, duration, sanitized summary); OutboxEvent (ID, kind, entity, state, retry metadata).
Use explicit FK constraints, UTC timestamps, appropriate indexes, concurrency/idempotency guarantees. Final ERD and status transitions are deliverables of milestone 1, not frozen details.

## Public REST API (proposed)
POST /api/auth/register; POST /api/auth/login
POST /api/chat/conversations; GET /api/chat/conversations
GET/POST /api/chat/conversations/{id}/messages
GET /api/orders; GET /api/orders/{id}
GET/POST /api/tickets; GET /api/tickets/{id}; PATCH /api/tickets/{id}/status; PATCH /api/tickets/{id}/assignment; POST /api/tickets/{id}/comments
POST /api/ticket-drafts/{id}/confirm (idempotent)
GET/POST /api/documents; DELETE /api/documents/{id}; POST /api/documents/{id}/retry
GET /api/dashboard/statistics
Return 401/403/404 as appropriate without leaking ownership, validation errors via ProblemDetails. Create OpenAPI contracts; cap message and file sizes.

## Initial success targets (proposed, not measurements)
- 90% correct grounded answers on a curated evaluation set (report sample count and citation accuracy separately).
- 95% valid test tool calls succeed; measure failures and retries.
- Typical initial chat answer within 10 seconds as a target, report p50/p95 and model/network constraints rather than promise a guarantee.
- No unauthorized disclosures in the defined security test suite; every business action audited.

## Source material
Derived from the user's SupportAI planning conversation and classroom workflows (Telegram -> AI Agent -> Telegram, Gemini model, memory, Qdrant and Gmail tools; PDF form -> extraction -> Qdrant with data loader/splitter/embeddings). Exact exported classroom JSON is not supplied. Recreate equivalent functionality after verifying node versions. Do not assume classroom retrieval succeeded or copy live credentials.

