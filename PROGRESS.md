# SupportAI progress

## Final stabilization

[Acceptance decision](docs/ACCEPTANCE.md) and [measured runs](docs/EVALUATION.md) supersede earlier checkpoints below. Final prompt 1455 characters. Both 20-case runs preserved alongside unchanged baseline. Task checks 17 then 18. Final p50 7.621 s, p95 60.839 s. Two upstream deadlines remain. WorkflowClient failures now classified without raw payloads. Full Edge demo, all three local notifications, security scripts, adversarial PDF retirement rerun and version purge passed. Main builds, 12 unit, 10 integration and six Angular tests passed. Clean source install and SQL backup restore passed on isolated LocalDB. Isolated Compose imported five workflows and initialized Qdrant. Scoped API startup, stop and restart verified. No full external-machine or hosted CI result.

Stabilization preflight verified both containers, SQL, API and MCP. Baseline 502s correlate with three workflow timeouts, including one backend deadline. No retained provider response for those failures. Published prompt revision via scripts/stabilize.cjs with unchanged model, credentials, security controls and timeouts. Started an independent 20-case report.

## Latest local verification

M2 browser trace 692cb139-f50c-40c6-9536-48f83872abe1 passed after the prompt revision. Earlier trace and timeout are recorded in docs/EVALUATION.md. M3 and M6 concurrency fixture verified expired draft 409 and four confirmations producing one ticket and outbox row. M4 and M5 retrieval and all five tools observed, including resolved GetTicketStatus (6 ms callback). M7 Edge verified three roles and mobile orders, screenshots in docs/screenshots. M8 20-case evaluation passed 17 automatic task checks before precision revision. Final backend run passed 12 unit and 4 integration tests. Latest Angular build 327.01 kB. M9 local runbook and CI definition available. Remote CI, clean-machine restore and broader adversarial testing remain open.

Test-Access verified new registration, customer role, admin denial, two security stamp revocations, tampered JWT rejection and rejection of customer JWT alone at all five internal endpoints. Six Vitest tests passed including auth interceptors and guard. Angular production build 326.88 kB. Seven workflow snapshot files checked for credential bindings, zero credential references. Five current exports documented.

Top-1 rerun passed (returns 26730 ms, delayed order 8698 ms, each only correct policy version and page). Published Error Handling and linked all four webhook workflows through OAuth MCP. Test-InvalidPdf.ps1 confirmed failed indexing, 409 activation rejection, retry failure, deletion and sanitized Error Trigger callbacks for executions 63 and 65. First browser live chat reached both callbacks but returned 502. Evaluation underway. CI workflow added, remote CI untested.

M4–M6 live checkpoint. Four MCP SDK validations passed, linked credential references and published ingest, embed, notify. Error trigger draft still needs linkage and test. Extract PDF 1.2 returned the carrier passage. Gemini embedding 2 returned 768 values. API rebuilt, 15 tests passed. Ten outbox rows Delivered and ten local .eml files. Upload with generic MIME rejected, explicit application/pdf accepted. Test-Knowledge activated both version 1 documents. Return question 10983 ms with SearchKnowledgeBase, carrier trace 4836 ms with GetOrderStatus and SearchKnowledgeBase. Both included an irrelevant second source. Reduced retrieval to one best hit per query pending verification.

OAuth update_workflow and publish_workflow connected four HTTP Request Tool 4.5 nodes, credentials omitted from supportai-business.json. Test-Portal.ps1 verified all four seeded logins, 401 missing auth, 403 role boundaries, 404 foreign orders, tickets and conversation reads/writes, claim and resolution. First chat test mixed injection with complaint, draft lookup failed closed (404). Isolated rerun selected GetOrderStatus (1 ms), no business call on injection, PrepareSupportTicket (17 ms), foreign confirmation 404, repeated owner confirmations same ID. Chat durations 26526, 18211 and 5883 ms. No general accuracy claim. scripts/policies.py generated two fictional PDFs under docs/policies, visually inspected and extraction checked. Indexing outstanding.

Recovery follow-up. SQL online after elevation, 19 tables including migration history, two orders. All readiness flags true. n8n to host returned 200. OAuth MCP published chat history (six turns of 600 characters). Live synthetic excessive history 400 and valid recall 200 with matching IDs. Angular rebuild and three tests passed. dotnet test --no-restore -m:1 passed 11 unit and 4 integration after adding AgentTools.cs.

Recovery checkpoint 2026-12-23. npm run build passed after HealthResponse rename (326.44 kB). Vitest timed out starting a worker, zero tests executed. Docker Desktop and existing containers started. SQL stopped and service control denied. Cases.cs and portal row version handling require verification.

| Milestone | Status | Evidence |
|---|---|---|
| M0 | Complete | Workspace, toolchain, ports, architecture and MCP discovery reviewed |
| M1 | Complete | Builds passed, 9 automated tests passed, live browser, outage, recovery and volume checks passed |
| M2 | M2.2 verified previously, integration in progress | Saved HTTP suite and calculator rerun. Angular HealthResponse renamed after TS2395. |
| M3–M9 | Partial | Foundation migration, Identity, portal, chat and Cases.cs exist. Live verification outstanding. |

## 2026-12-22 — M0

Read-only project inspection found SDK 10.0.116, Node 24.24.0, npm 11.6.2, Angular CLI 21.2.8, Git 2.54.0.windows.1, Docker CLI 29.4.1 and Compose 5.1.3. No accessible n8n MCP tools. Use the .NET CLI for net10.0 with installed Visual Studio 17.14. The .NET CLI reported first-run HTTPS certificate installation. No project files changed during M0.

## 2026-12-22 — M1 prerequisite check

Owner approved Windows-hosted Angular, API and existing default SQL Server with a dedicated development catalog. Compose is limited to n8n and Qdrant. Owner reports Docker storage on E: and five-minute Resource Saver.

- Get-Service and Get-Process confirmed MSSQLSERVER and Docker Desktop processes running. Seven SQL processes used about 362 MiB combined working set. Get-Counter reported 2,075–2,417 MiB available RAM. Get-PSDrive reported about 18.2, 100.9 and 358.2 GiB free on C, D and E respectively. No TCP listeners observed on 4200, 5080, 5678 or 6333.
- Docker version/info probes received access denied on both default and Linux engine pipes. Docker client configuration also inaccessible. Engine resources remain unverified.
- sqlcmd using localhost and local shared memory failed during security negotiation. Integrated SqlConnection failed to generate an SSPI context. No SQL permission result or database creation. Owner-reported server version and edition remain unverified in this session.
- Documentation only. Updated PLANS.md, docs/PROJECT_SPEC.md, docs/LOCAL_SETUP.md and PROGRESS.md. No builds, application tests, container startup, workflow operations or MCP registration. No service or database changes.
- Next action is to repeat the checks in docs/LOCAL_SETUP.md from a development session with access to both Docker Desktop and Windows integrated authentication. Resume approved M1 only after successful verification.

## 2026-12-22 — M1 implementation

- Windows-context checks resolved the sandbox limitation. Docker 29.4.1 Linux x86_64 reported 8,212,660,224 bytes. SQL Server 17.0.1165.4 MSSQLSERVER returned all three create/alter permission flags and no existing SupportAI_Dev. Created only SupportAI_Dev. Windows-authenticated SELECT 1 passed. No instance configuration changes, business tables or migrations.
- Moved starter files to the repository root, initialized Git locally and verified git check-ignore .env. Git required a user safe.directory exception scoped to D:/Coding/Projects/SupportAI because the sandbox owned the newly initialized .git. No commit or push.
- Added six .NET projects, strict Angular workspace and lockfile, local Compose and secret initialization, setup guide, ERD and architecture notes. Docker Compose config --quiet passed. Initial registry TLS timeout required a retry.
- Fixed NU1902/NU1903 on the SQL client's transitive PKCS dependency with 10.0.16. dotnet build succeeded with zero warnings/errors. dotnet test --no-build passed 4 unit tests and 2 HTTP integration tests with a stub probe. Angular 21.2.28, CLI 21.2.34 and TypeScript 5.9.3 installed locally. npm run build passed.
- Live API and OpenAPI returned 200 with the expected Angular origin. Cold probes timed out under load. A subsequent readiness request returned 503 with SQL true and both absent containers false. See follow-up evidence below.

### Final M1 evidence

- Angular CLI 21.2.34 production build passed. Vitest fork workers timed out twice before running tests. With one thread in vitest.config.ts, npm test -- --watch=false passed all 3 UI tests (ready, dependency failure, unavailable API). npm audit --omit=dev reported 0 vulnerabilities.
- Both pinned images pulled after retry. The initial n8n cold start took roughly four minutes and exceeded the initial health allowance. Extended the startup grace period to 300 seconds and documented a 480-second Compose wait. Docker reported healthy n8n 3.7.4 and Qdrant v1.21.0 on 127.0.0.1 ports 5678 and 6333. Both direct readiness endpoints returned 200.
- scripts/Test-Stack.ps1 passed against the real stack. API readiness 200 initially. Stopping only project Qdrant yielded live 200 and ready 503 with SQL and n8n still available. Qdrant restarted and n8n restarted and was recreated for the revised configuration. Both named-volume markers survived and were removed. Final readiness 200 with all flags true.
- Headless Edge loaded http://localhost:4200, displayed “All services are ready.” and rendered 3 Ready badges. API allowed the Angular origin and omitted the CORS allow-origin header for localhost:4201. Git ignored local secrets and server logs.
- Owner registration and authorized MCP connection remain manual per docs/LOCAL_SETUP.md. No n8n MCP tools were available. No workflow, credentials export, Gemini request, M2 work, commit or push. Local servers left running for review. Available host memory dipped below 1 GiB during initial setup, so allow time for cold starts.

## 2026-12-22 — M2 checkpoint 1 only

Created SupportAI - Chat Agent v1 in local n8n 3.7.4 via OAuth MCP after SDK, best-practice and installed-node discovery. The draft uses Gemini 3.1 Flash-Lite and Calculator. The local credential was auto-matched under its default name and approved for live tests. No key was accessed. No publication or application changes.

- Manual execution 1 was discarded with retention off. Repeated with temporary synthetic manual retention. Execution 2 rejected whitespace (400). Executions 3–6 returned 200 for greeting, damaged parcel guidance, price total and unsupported refund policy. Execution 7 selected arithmetic without an explicit tool request. Calculator node output verified 706.15 (115 ms) and 391 (2 ms). These are response-node statuses, not HTTP tests.
- Restored manual saving to false and verified success/error saving disabled. Existing synthetic records may remain. Confirmed 10 nodes, inactive export, resolved links and no credential references. See [node guide and execution evidence](automation/n8n/README.md).
- Review before continuing. Bind a separate Header Auth credential and check real authenticated HTTP behavior in a later approved step. Provider failure mapping is configured but untested. No RAG, memory, business operations, frontend or backend changes. M2 remains open.

## 2026-12-23 — M2.2 partial verification

- OAuth MCP confirmed unpublished Chat Agent v1 on n8n 3.7.4 with Header Auth connected (display label Header Auth account). No secret read or credential changes. The owner previously observed 403 for missing and wrong headers. Independent POST probes returned 404 on both because the test listener was not registered. These are inconclusive for authentication.
- Added scripts/Test-ChatWebhook.ps1 and documented local activation. Offline response fixtures passed. An isolated loopback HTTP fixture with generated dummy input passed eight cases, including request ID, contract, calculator flag and 502 assertions. These are runner checks only.
- The interactive run produced no live report. Correct-secret empty body, invalid IDs, message type, greeting, 23 × 17, ID preservation, response contract and simulated 502 remain unverified over HTTP. M2.1 execution 7 verified calculator output 391 through MCP only.
- Temporarily instrumented the draft via MCP for a calculator observation flag and simulated invalid output. Restored and compared all three affected nodes. Confirmed unpublished state and manual saving disabled. No app integration or User Secrets changes. Resume with the owner at the terminal and editor, coordinate diagnostics before running the full suite.

### 2026-12-23 — M2.2 runner repair and evidence review

- The requested live report was absent on inspection. The only file found was .local/fixture/webhook-results.json, an isolated fixture, excluded from acceptance. MCP listed retained manual executions 2–7 only. Retention is off, so absence of a record does not establish whether a request ran.
- Rechecked execution 7 via MCP, selecting only calculator. Execution status success and numeric observation 391 confirmed. This is earlier manual evidence, not proof for a new HTTP transaction.
- Fixed missing reports before the first completed request. The runner now records progress, listener timeout and sanitized per-run history. Offline contract checks and a simulated first-request 404 timeout regression passed. Added guarded MCP apply, restore and check operations to scripts/chat-diagnostics.cjs. Read-only baseline check passed. The draft remained unpublished and execution saving disabled.
- New live report 781b445364bc4d908556f65d19c81cb5 currently shows WaitingForInput, zero completed requests and no pending restoration. Prior owner observations cover missing and incorrect headers (403 each). No new live pass or failure claimed. Pending live verification of 400 validation, 200 success, 391 calculator observation, correlation, JSON contract and controlled 502. No M2.3 changes.

## 2026-12-23 — M2.2 complete

Initialized new SupportAI - Local API and SupportAI - Internal Header Auth credentials using private RAM import and .NET User Secrets. Original credential unchanged. MCP bound the new service identity. Test-ChatWebhook.ps1 -LocalRuntime against loopback with temporary instrumentation returned 403/403, 400 for empty body, invalid identifiers and numeric message, 200 greeting and calculation, and 502 simulated invalid agent output. All relevant IDs and contracts passed. Run 3782851147fa4d2ea00b43d435894330 initially missed the calculator flag because observation normalization assumed a scalar. Reran Calculator with structured observation matching and verified 391 and tool flag. MCP restored the three original nodes, verified settings and published the clean local workflow. No public exposure. Chat and Identity development proceed together to avoid a public application chat endpoint.

## Final verification checkpoint

Test-Versions.ps1 activated two revisions in sequence, observed only the newest active, checked Qdrant point counts and purged both temporary versions. Unsupported warranty retest returned no citations. Release publish to ignored .local/publish succeeded. OpenAPI and Angular returned 200 and the readiness probe reported SQL, n8n and Qdrant available. No public deployment or Git publication.
Final Edge trace 7b783492-b822-4a95-b362-cce697438342. SQL-derived calendarDaysLate returned five. Assistant cited the three-day threshold and correctly explained that a trace can be requested now. All role navigation passed. Final dotnet test 12 unit and 4 integration passed, Release publish succeeded. API launcher 23232.

