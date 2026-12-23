Current verification is recorded in [acceptance](ACCEPTANCE.md). This file preserves the design and acceptance targets. Implementation differences and observed limits are documented in the verification report.

# Security, testing and evaluation

## Security baseline
- JWT/Identity plus backend policies and per-resource checks on every endpoint. No role or ownership inferred from user prompt, client-provided ID or model output. Service-to-service authentication plus signed/opaque scoped delegation for AI tools. Test token tampering, expiry, wrong audience, another user's order/conversation and missing auth.
- Restrict n8n, Qdrant and database to local/private network. Angular communicates with API only. Configure narrow development CORS; HTTPS where appropriate. No public tunnel without owner approval.
- Secrets: use local ignored configuration, .NET user secrets, n8n credentials; `.env.example` lists placeholders. Do not commit `.env`, user secrets, n8n credential exports, data volumes or real records. Mask headers, cookies and tokens in logs and screenshots. Review workflow exports for embedded secrets before committing.
- Validate PDF size/type/content; use safe generated file names and storage paths, no arbitrary URLs or path traversal. Consider malicious documents as prompt injection input. Limit retrieval to approved active documents; citations must map to verified retrieval. Do not store private customer data in shared Qdrant.
- Ticket confirmation: .NET verifies authenticated ownership, draft expiry, validity and explicit confirmation; use a unique draft constraint/transaction to prevent duplicates under concurrency. LLM cannot confirm. Outbox for notifications. Avoid logging full prompts or model reasoning; redact PII, limit retention.
- Bound model tool iterations, max request/response size, latency and retry budgets. Fail closed on auth errors, fail gracefully on provider unavailability. No refunds, payments, or real email until separately approved.

## Test plan
Unit tests: business rule validation, ticket state transitions, draft expiration, ownership decisions, DTO and response validation.
Integration tests: EF migrations against disposable test database, seeded users and orders, identity/roles, public/internal APIs, signed delegation negative cases, idempotent ticket confirmation, indexing callbacks and outbox retry behavior.
Frontend: typed API contracts, authenticated routes, loading/errors, citations, ticket confirmation, responsive accessible UI. Test critical interaction paths.
AI evaluation: curated fixture set (start with 20–30 cases; expand), expected policy citation/chunk and tool use or refusal. Include unsupported questions, multi-step late-order request, unauthorized ID, ambiguous request, injected instructions in chat and PDFs, invalid tool arguments, invalid structured output, stale/deleted document, simulated model/tool outage. Track accuracy, valid citation rate, tool selection/task completion, p50/p95 latency, cost/token usage where available, and test sample size. Separate mock tests from live Gemini/Qdrant smoke tests. Record failures and improvements; no claims of production readiness solely from demo.

## Acceptance scenarios
1. Angular -> .NET -> authenticated n8n -> Gemini -> validated response displayed; observed request trace.
2. Valid own order retrieved; another customer's order rejected even under injected prompt.
3. Policy answer cites indexed evidence; unsupported question admits no evidence.
4. PDF indexing is observable; duplicate job does not duplicate chunks; removed policy is not retrieved.
5. Ticket draft shown; no final ticket until explicit confirmation; repeated/concurrent confirmation returns same result.
6. Email goes to approved test sink only; failed delivery status visible, no unsafe blind retry.
7. Network/model failure returns controlled error; logs contain correlation IDs and no secrets.
8. Fresh clone instructions work with pinned versions and manually configured credentials.

