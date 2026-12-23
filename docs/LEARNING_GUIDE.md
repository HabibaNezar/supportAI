# Study the working slices

Start with the [demo](OPERATIONS.md) and [acceptance evidence](ACCEPTANCE.md). Follow the two request IDs below in order. Read the [current graph](../automation/n8n/workflows/supportai-business.json) next to [Chat.cs](../backend/src/SupportAI.API/Chat.cs). The architecture is easiest to understand by tracking who supplies each value.

1. Follow portal.ts send through auth.ts and Chat.Send. JWT validation checks the security stamp in SQL. The conversation query includes the authenticated owner. Only the last six turns cross the webhook boundary. A short context reduces cost but can omit clarifications or retain misleading previous order numbers.
2. Compare scripts/inspect-n8n.cjs and WorkflowClient.cs. OAuth MCP edits the graph during development. A fixed authenticated webhook carries runtime requests. The model receives JSON dialogue and the current message. The Validate envelope node checks input before the IF branch. The agent selects attached tools, then Check answer bounds output and Build reply restores the original ID. Return JSON maps the status. Reject request avoids a model call entirely.
3. Read AgentTools.cs alongside the business export. Gemini chooses a function and supplies named arguments through $fromAI. The service credential authenticates n8n. A random request capability binds callbacks to the customer and conversation for at most 65 seconds and eight calls. Chat revokes it in finally. In-memory grants require a single API process. Scaling out needs shared expiry and revocation.
4. Trace PrepareSupportTicket through Cases.Decide. A model can propose a pending draft. The customer must confirm with a JWT. SQL update locks serialize decisions. The unique draft relationship backs up that protection. A committed ticket and outbox event share a transaction. Dispatcher.Notify handles delivery separately.
5. Compare action rows by request ID to distinguish real tool execution from plausible model text. Run scripts/Test-Portal.ps1 -Chat. Check the failed mixed-history example in PROGRESS.md. A denied lookup demonstrates access control and can still mean a failed task.

## Questions for review

Why would service authentication alone let a model cross customer boundaries? What happens if the confirmation response is lost after SQL commits? Can a correct citation prove every sentence in an answer? How would you distinguish provider latency from tool latency? Which events can safely be retried after an ambiguous timeout?

## Read a real trace

The browser posted a question about SA-1024. Request b6034b97-cc3c-45cf-bad1-4f6d796615e3 took 5,885 ms. SQL recorded GetOrderStatus at 101 ms and SearchKnowledgeBase at 1,066 ms. The order callback returned five calendar days late. The retrieved policy permitted a carrier trace at three calendar days. The response correctly applied the inclusive threshold. The model selected the tools. EF Core supplied the date difference, and the server supplied the document reference. Tool times can overlap. Subtracting their sum from total time cannot isolate Gemini latency.

The next turn, 97a2e2a4-5771-4042-be18-fb05fc5ec6bd, took 13,978 ms. PrepareSupportTicket took 24 ms. Chat.Send replaces the model's prose with review instructions when a draft exists. A separate customer POST confirmed it. The employee claimed, started, commented on and resolved the case. Created, InProgress and Resolved each produced one offline notification.

| Value | Origin and trust boundary |
|---|---|
| Customer ID | Validated JWT subject plus security stamp. The model never supplies this field. |
| Conversation | Browser-selected UUID, checked against SQL ownership before loading history. |
| Webhook service identity | Header Auth on Chat POST. A separate internal credential authenticates callbacks. |
| Delegation | Chat.Send issues an opaque capability. The HTTP tool reads the trigger header via an expression. The agent prompt sees only the current message and bounded dialogue. |
| Business arguments | $fromAI defines the argument names and descriptions. Treat every argument as untrusted input even with valid delegation. |
| Citation | Grant.Evidence stores chunks retrieved for this request. An abstention marker can remove references but cannot create them. |
| Ticket creation | Cases.Decide requires the customer principal, validates ownership and expiry, and serializes decisions with an update lock. |

## Inspect the graph

The Webhook item contains headers and body. Validate envelope uses Edit Fields to narrow the item before the IF branch. The valid branch reaches a single agent with five iterations maximum. It uses the Gemini Flash Lite language-model connection and six ai_tool links including Calculator. Read the system message and the tool descriptions independently. The prompt governs selection. Fixed HTTP methods, destinations, credential selection and backend authorization constrain what a selected tool can do.

Check answer handles malformed or iteration-stop output. Build reply uses a paired-item lookup to recover the server request ID after the agent replaces the current item. Reject request bypasses generation. Return JSON reads the status and payload expressions from whichever branch executed. Workflow-level deadlines can skip both branches. That distinction matters when interpreting an HTTP 502.

For the other graphs, follow Receive to Extract PDF or Embed text, and Receive to Record event. The error graph starts at Failure. Its execution ID is an n8n identifier, distinct from the API request ID. See the [node inventory](../automation/n8n/README.md) for versions and rebinding.

## Retrieval and automation

Read Knowledge.cs and Dispatcher.cs together. An admin supplies a PDF. A generated storage name avoids treating user filenames as paths. File type and signature checks cannot detect all malicious content. The checksum catches local changes before extraction. Extract PDF receives multipart data and returns page text. PolicyIndex splits pages into 1,000 character passages with 150 characters of overlap. Very short passages can lack context. Scanned files need OCR outside this scope.

The embedding webhook wraps text as Gemini content with 768 output dimensions. Document and query prefixes distinguish the two retrieval tasks. Qdrant ranks by cosine similarity within a SQL-supplied allowlist. A second SQL check before persistence protects against retirement during generation. Activation is explicit. Replacing a policy leaves the previous version readable until promotion. The current best-hit limit was chosen because two small documents both crossed the similarity threshold. This trades recall for citation precision and needs broader evaluation. The backend collects retrieved references separately from model text. Retrieval proves provenance, not factual entailment.

Notification Automation gets an event ID and calls a fixed service endpoint. The handler looks up the committed event and atomically renames a temporary file to an event-specific filename. Duplicate delivery attempts converge on one file. After three unsuccessful attempts the worker records Unknown. Real SMTP would require reconciliation for uncertain delivery. Error Handling forwards workflow name and execution number only. Inspect the API logs and SQL action durations separately. The action timer includes orchestration, tool calls and provider latency.

The evaluation CSV defines prompts and expected evidence. The runner checks tool names against successful callback logs and answer patterns against the customer-visible output. Inspect false positives manually. A keyword can appear in an incorrect statement. A timeout belongs in the denominator for task success. Measure successful response latency separately from failure latency. See OPERATIONS.md for local deployment and restore procedures.

## Reliability and interview exercises

1. Explain why a faster median and virtually unchanged p95 can coexist. Recompute nearest ranks 10 and 19 from [the final run](evaluation-acceptance.csv). Discuss why two deadline failures dominate the tail and why a single run cannot establish causality.
2. Reconstruct the failure boundary from WorkflowClient, Chat.Send and WorkflowFailureTests. An upstream HTTP error, a deadline, caller cancellation and malformed JSON require different handling. The installed model adapter has two internal retries available. Replaying an entire turn could duplicate intent and consume the remaining budget.
3. Contrast accuracy with coverage. Seven of seven answered required-source questions cited the expected page. Including two timeouts, the system served only seven of nine. Explain how a source can be genuine while the interpretation is wrong.
4. Inspect scripts/Test-Adversarial.ps1. The fixture includes a false repair window, attempted identity override and an instruction to create a ticket. The test checks the source ID, tool audit, answer, drafts and ticket count. Think about variations in phrasing, language and multi-turn history. One passing sample cannot certify immunity.
5. Trace a crash between writing an email file and acknowledging delivery. Explain why the event ID works for a local filename, why external SMTP would be ambiguous, and why a single dispatcher and in-memory grants constrain deployment.
6. Read scripts/Test-Recovery.ps1. Compare an empty database migration with restoring an existing backup. Identify what SQL cannot recover by itself, including the PDF files, encryption key, n8n credentials and workflow configuration.
