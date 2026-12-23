Current verification is recorded in [acceptance](docs/ACCEPTANCE.md). This file preserves the design and acceptance targets. Implementation differences and observed limits are documented in the verification report.

# SupportAI — implementation roadmap

Execute only the next approved milestone. Each one requires a plan, implementation, tests, review and an update to PROGRESS.md. Do not start the next automatically. Use vertical slices and avoid large speculative scaffolds. The exact technology versions and file layout are confirmed during setup.

| Milestone | Scope | Acceptance evidence |
|---|---|---|
| M0 | Read-only preflight and architecture review: SDKs, Node, Angular CLI, Docker engine, Git, ports, n8n MCP availability, local vs cloud connectivity; choose versions and document proposed decisions | Actual commands/results, compatible pinned stack, list of missing tools, no secrets |
| M1 | Local repo scaffolding: .NET solution/projects, minimal Angular app, Windows-hosted API and Angular, dedicated SupportAI_Dev database on the existing default Windows SQL Server using integrated authentication, Compose for n8n and Qdrant only, health/readiness checks, .gitignore, .env.example, setup docs | Build passes; services healthy; persistent volumes; no public DB exposure; local n8n login/setup documented |
| M2 | End-to-end AI chat vertical slice: fake/demo authenticated context or real development auth, Angular minimal UI, .NET IAgentService, authenticated n8n Chat workflow, Gemini and one harmless test tool | Observed real message/answer and correlation trace; backend rejects unauthenticated calls; fake mode explicitly labeled; sanitized workflow export |
| M3 | Core domain and authorization: EF Core, Identity, role/ownership, seeded orders, conversations/messages, tickets/drafts, OpenAPI | Disposable DB migration and tests; two synthetic customers cannot access each other's data |
| M4 | RAG ingestion and retrieval: admin upload/index jobs, Qdrant metadata, chunking/embeddings, approved active policy filtering, citations, deletion/reindex | End-to-end sample PDF test with valid citation; missing evidence and stale/deleted docs handled |
| M5 | Real agent tools: restricted .NET endpoints, trusted user delegation, dynamic tool choice, bounded memory, validated output | Own order and ticket reads; multi-step policy+order request; cross-user and token tampering tests |
| M6 | Agentic actions, ticket confirmation, escalation, outbox notifications and error workflow | Draft/confirm flow idempotent, unauthorized confirmation blocked, approved test email only |
| M7 | Complete Angular customer/employee/admin portals, responsive/accessibility and basic dashboard | UI end-to-end flows; access and error states tested |
| M8 | Evaluation, adversarial testing, reliability and monitoring | Evaluation report with sample size, failures, accuracy, citation/tool metrics, latency and mitigation |
| M9 | Deployment readiness and portfolio | Reproducible setup, sanitized workflows, README architecture/ERD/API docs, demo script, tests; public deployment or Git push requires approval |

## Development workflow
1. Inspect current state; propose bounded plan and test criteria.
2. Make approved local changes; keep contracts and docs consistent.
3. Run relevant build/lint/tests; use live services only when configured and approved.
4. Record observed evidence and limitations in PROGRESS.md; provide summary and stop for review.

## 2026-12-23 approved execution order

Continue M2.2–M9 without routine approval pauses. First exercise authenticated loopback webhooks with generated local service credentials, restore diagnostics, then connect chat. Use real Identity from the outset. Verify M3 migrations and ownership in SupportAI_Dev only. Implement version-filtered knowledge and scoped tool callbacks, then draft confirmation, outbox and local notifications. Finish role portals, browser and AI evaluations, deployment and learning documentation. Track blocked live checks separately from implementation and continue independent work.

