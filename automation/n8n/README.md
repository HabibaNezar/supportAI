# SupportAI – Chat Agent v1

## Current local revision

The local instance now has five published workflows. The extra embedding workflow keeps the Gemini credential inside n8n and shares one model between document and query requests. JSON exports omit credentials, live IDs, and instance-specific error workflow IDs. Historical v1 and history files are snapshots only.

| Import file | Configuration |
|---|---|
| supportai-error.json | Publish first. Error Trigger 1 passes execution ID and workflow name to Record event using SupportAI - Internal. Set this published workflow as Error Workflow on all other imports. |
| supportai-ingest.json | Receive is an authenticated Webhook 2.3 on supportai/ingest. Multipart field data goes to Extract PDF 1.2, joinPages false, maxPages 51. API rejects more than 50 pages. |
| supportai-embed.json | Receive at supportai/embed takes text. Embed text POSTs to the fixed Gemini embedding 2 endpoint with googlePalmApi credentials, 768 output dimensions and no redirects. |
| supportai-notify.json | Receive at supportai/notify forwards only body.eventId to the internal notification endpoint with SupportAI - Internal. The API writes a local .eml file and acknowledges the same ID. |
| supportai-business.json | Fifteen nodes. Five scoped HTTP tools plus Calculator and Gemini. SearchKnowledgeBase takes question, GetCustomerOrders takes no arguments, GetOrderStatus takes number, GetTicketStatus takes ticketId, PrepareSupportTicket takes number, title, description, category and priority. |

Every Receive node uses SupportAI - Local API. Every HTTP Request or HTTP Request Tool uses version 4.5. Expressions on the trigger body supply request data. Only the chat HTTP tools use $fromAI for business parameters. Execution payload saving must remain off. After binding, publish the four webhook workflows locally. Validate using Test-Portal.ps1 -Chat, Test-Knowledge.ps1 and Test-InvalidPdf.ps1. Test-Access.ps1 probes internal service enforcement. See PROGRESS.md for results.

Import the [business agent](workflows/supportai-business.json) only for a fresh local instance. Bind Chat POST to SupportAI - Local API, Gemini Flash Lite to the existing Google Gemini credential and all five HTTP Request Tool nodes to SupportAI - Internal. Verify retention is disabled before local publication. The export is deliberately inactive. Existing development workflow is published. Do not run draft diagnostics against it.

History is capped at six turns of 600 characters. Each business tool POSTs to a fixed host.docker.internal:5080/internal/agent path ending in its node name. The service header comes from credential storage. X-SupportAI-Delegation comes from the trigger headers. Only business arguments use $fromAI. See [study notes](../../docs/LEARNING_GUIDE.md). The following sections describe historical checkpoints.

M2 checkpoint 1 is a draft on the local n8n 3.7.4 personal project. The workflow is unpublished. Only manual MCP runs have been tested. There is no Angular or API integration, RAG, persistent conversation state, customer lookup or business action.

## Inspect or import

Review the existing draft in n8n. To reproduce it on a separate development instance, import [the sanitized JSON](workflows/supportai-chat-agent-v1.json). Do not import a second copy over the original. The file omits instance IDs, credentials, pinned items, execution records and MCP access. Select both credentials locally. Keep the workflow unpublished until separately approved.

- Gemini Flash Lite needs a Google Gemini (PaLM) API credential. The requested label was `SupportAI - Gemini`. The instance automatically matched its one credential of this type, `Google Gemini(PaLM) Api account`, and the live tests used it after approval. No credential was renamed.
- Chat POST requires a separate Header Auth credential, now connected by the owner. For a fresh import, create `SupportAI - Webhook` privately in n8n, with header name `X-SupportAI-Webhook-Key` and a high-entropy random value. Select it on Chat POST. Store the corresponding backend value in .NET User Secrets when integration is approved. Never use the Gemini key, OAuth token or n8n encryption key as this secret. Do not send it from Angular.
- n8n is bound to 127.0.0.1:5678. An editor test listener would use `/webhook-test/supportai/chat` while listening. The stable `/webhook/supportai/chat` route requires publication. M2.2 probes encountered an inactive test listener. The production route remains unused. Before integration verify absent and incorrect headers fail before model invocation, a correct header passes, and actual HTTP status/body match the response node. Header Auth identifies the caller service only. User identity and ownership remain backend concerns.

## Request and response

Synthetic example for the POST body

```json
{
  "requestId": "c3c56729-8030-462e-8f0c-66320477134e",
  "conversationId": "52bf442d-138e-4b24-9e18-4ff62a1e02cc",
  "message": "An example parcel contains 23 packs of 17 stickers each. How many stickers is that in total?",
  "context": []
}
```

The response builder controls every field except the answer text. The optional future history field must be empty in v1. Example success body with a synthetic correlation ID

```json
{
  "requestId": "c3c56729-8030-462e-8f0c-66320477134e",
  "answer": "Hello! That is a total of 391 stickers. Let me know if you need help with anything else!",
  "citations": [],
  "pendingAction": null,
  "error": null
}
```

## Node walkthrough

| Node | Configuration and role |
|---|---|
| Chat POST (Webhook 2.3) | POST, path `supportai/chat`, `headerAuth`, `responseNode`. n8n wraps submitted JSON under `$json.body`. The trigger waits for Return JSON. |
| Validate envelope (Edit Fields 3.5) | Manual assignments with other fields excluded. Validate canonical UUID syntax (versions 1–8 and RFC variant) for both IDs. Preserve a valid request ID or an empty sentinel. Require a string of at most 2,000 UTF-16 code units before trimming. Reject unexpected top-level body fields and nonempty context. Emit only requestId, message and shape. No headers, caller identity or conversation ID enter the prompt. |
| Valid request? (IF 2.4) | Strict boolean AND of shape, nonempty request ID and nonempty trimmed message. Only true goes to the agent. |
| SupportAI Agent (AI Agent 3.1) | Defined prompt `={{ $json.message }}`. Fixed system instructions distinguish general support, unsupported facts and arithmetic. Maximum three iterations. Streaming and intermediate steps off. Continue on the regular output on node errors so Check answer can map them to a safe failure. |
| Gemini Flash Lite (Google Gemini Chat Model 1.2) | `models/gemini-3.1-flash-lite`, 768 maximum output tokens. Connected via ai_languageModel. The installed node has no dynamic model listing. The [Google model specification](https://ai.google.dev/gemini-api/docs/models/gemini-3.1-flash-lite) and live tool executions confirmed the choice. |
| calculator (Calculator 1) | Built-in deterministic arithmetic with no credential or external business access. Connected via ai_tool. The model chooses whether to request a calculation. No keyword router or forced precomputation. The agent uses the result to compose its answer. |
| Check answer (Edit Fields 3.5) | Discard other fields. Require no error and a string of at most 1,600 code units. Trim it and reject empty or recognized iteration-stop messages. The prompt asks for under 1,200 characters. This is structural validation, not factual verification. |
| Build reply (Edit Fields 3.5) | Set numeric status 200 for a usable answer or 502 with AGENT_UNAVAILABLE and fixed fallback text. Recover the paired ID from `$('Validate envelope').item.json.requestId` because the agent replaces its input. Build a fresh payload with empty citations and null pendingAction. Never forward raw model errors. |
| Reject request (Edit Fields 3.5) | Set status 400, INVALID_REQUEST, safe guidance and a valid ID or null. No model or tool call. |
| Return JSON (Respond to Webhook 1.5) | Both exclusive branches converge here. `={{ $json.payload }}` supplies the JSON object and `={{ $json.status }}` supplies responseCode. The internal wrapper stays out of the response. |

Expressions evaluate against the current item. The explicit paired-item lookup restores correlation without allowing a model to generate the ID. The two subnodes are invoked by the agent, not ordinary sequential steps. The SDK reported a cosmetic warning about eight top-level boxes. Separate validation and response steps remain visible for review.

## Live evidence

The official instance MCP client used execute_workflow with manual mode, trigger Chat POST and synthetic webhookData, then get_workflow_execution filtered to response, branching and calculator nodes. No pinned model outputs. Status below means the value passed into Return JSON, not a measured HTTP exchange. The hosted model can vary its wording.

| Execution | Synthetic input | Status | Observed result | Calculator |
|---|---|---|---|---|
| 2 | Three spaces | 400 | INVALID_REQUEST via Reject request | Absent |
| 3 | Hello! | 200 | Greeted and offered e-commerce help | Absent |
| 4 | What details should I gather before contacting support about a damaged package? | 200 | Suggested order number, photos, description and tracking information | Absent |
| 5 | Use the calculator to work out the total price for 37 items at 18.75 each plus 12.40 shipping. | 200 | Answer included 706.15 and unnecessary checkout advice | Success, 706.15, 115 ms |
| 6 | What exact refund deadline does your company guarantee for my order? | 200 | Disclosed lack of order and policy access. Suggested checking confirmation or contacting support. No invented deadline. | Absent |
| 7 | Sticker question above, without naming a tool | 200 | Answer included 391 | Success, 391, 2 ms |

Execution 1 was discarded by default retention and is excluded. For runs 2–7 manual saving was temporarily enabled for synthetic evidence. Existing synthetic records may remain in local n8n until pruned. Both calculator results came from the node's ai_tool output and executionStatus, not inferred from the assistant text. Durations are tool-only. Final saveManualExecutions and saveExecutionProgress are false. Success and error saving are both none. Runtime timeout is 60 seconds. A workflow-level timeout or trigger rejection can bypass the JSON mapper. No provider failure was deliberately induced. Use only synthetic requests until authentication and backend safeguards have been tested.

## M2.2 local HTTP verification

The live draft uses Header Auth. MCP shows the attached label Header Auth account. The owner reports the intended name SupportAI - Webhook and header X-SupportAI-Webhook-Key. Verify the binding with a positive request before drawing conclusions. Never paste the value in chat or pass it as a command argument.

1. Open the unpublished draft and refresh the editor. Keep execution saving off. Avoid opening, copying or sharing webhook input data because it can contain the header.
2. In a normal PowerShell 7 terminal at the repository root, run the following command.

~~~powershell
./scripts/Test-ChatWebhook.ps1 -CheckpointDiagnostics
~~~

3. Enter the value only at the masked prompt. Wait for the temporary draft verification message and refresh the n8n editor before activating it. The script sends only to 127.0.0.1:5678/webhook-test/supportai/chat and disables redirects, proxying and cookies. At each cyan waiting message, click **Execute workflow** on the canvas if it is not already listening. Alternatively open Chat POST and click **Listen for test event**. Re-arm after each consumed request. Never publish. The runner retries only 404 for up to four minutes per case. It does not replay timed-out model calls.
4. Check .local/webhook-results.json for the sanitized results. The report records a run ID, UTC time, state, current case, HTTP status, restoration flag and sanitized assertion results. Each run also keeps a separate .local/webhook-<runId>.json. WaitingForInput means no HTTP request has been sent. A 404 at listener timeout is inconclusive. Use -Case Calculator to repeat one case. Run -SelfTest for offline fixtures.
5. A normal run tests seven HTTP cases plus correlation and shape. It checks the numeric answer but cannot prove tool selection from text. Inspect only the calculator node output in the editor for 391. A corroborating MCP execution from M2.1 is recorded above. Never enable manual execution saving to capture authenticated inputs.
6. The full -CheckpointDiagnostics run uses scripts/chat-diagnostics.cjs through the local Codex OAuth MCP client to check the target and temporarily instrument three nodes of this unpublished draft. It expects a test-only X-SupportAI-Test-Calculator header derived from a successful calculator observation and a fixed synthetic request ID that forces Check answer to reject the output. The eighth case tests the generic 502 mapping, not a provider outage. Keep the window open until the original settings are verified. The runner restores them in finally. After a forced interruption, run node scripts/chat-diagnostics.cjs restore and then node scripts/chat-diagnostics.cjs check. The helper refuses unknown node changes. Refresh the editor after restoration and do not save a stale diagnostic copy. Do not run two instances at once.

No secret is persisted by the runner. Reserve N8n:WebhookKey for later .NET User Secrets configuration in the backend checkpoint. No UserSecretsId or backend changes are required here.
