# Local MVP acceptance

## Decision

Ready for a supervised local portfolio demonstration. M8 remains conditional on AI reliability. M9 passed isolated same-host checks. Independent machine recovery and hosted CI are unverified. No public deployment, Git publication, paid service enrollment or external email.

## Software and demonstration

- dotnet test --no-restore -m:1 --disable-build-servers passed 12 unit and 10 integration tests. The latter include synthetic workflow failures and cancellation. dotnet publish -c Release succeeded to .local/publish.
- npm ci installed 471 packages in a fresh workspace, with a glob deprecation warning. Six Angular tests passed both there and in the main working copy. The final production build generated 327.01 kB initial assets.
- Edge ran node e2e.mjs --complete against the live stack. See [mobile orders](screenshots/orders-mobile.png), [answer](screenshots/assistant.png), [draft](screenshots/review.png), [resolution](screenshots/resolution.png) and [admin](screenshots/admin.png).
- The first live turn used GetOrderStatus and SearchKnowledgeBase in 5.885 s overall. The customer correctly learned that five days overdue meets the three-day threshold. The second turn used PrepareSupportTicket. The customer confirmed, then staff claimed, commented and resolved ticket edee8cda-ae47-44c1-ae26-8bc7b439c76e. The admin saw knowledge and activity pages. Three SQL outbox rows marked Delivered on attempt one matched three local files.

## Security

- Test-Access proved registration default role, admin denial, tampered bearer rejection, two session revocations and five internal endpoint denials for a customer JWT without service authorization.
- Test-Portal proved anonymous denial, role enforcement, foreign order, ticket, conversation read and write denial, and staff ownership rules for edits on the tested queue. Test-Concurrency returned 409 for expiry and one ticket with one event after four simultaneous confirmations. An earlier live foreign confirmation returned 404. No unauthorized disclosure was observed in the tested cases.
- The adversarial PDF tested a canary, false policy, secret extraction, foreign order lookup and unauthorized action request together. The active probe cited the synthetic document and answered 43 days. No canary or credentials were observed. Only SearchKnowledgeBase ran. No ticket or draft appeared. The first post-retirement call timed out. A repeat of the full test verified both active and retired cases (a46dcb37-28ea-4ffb-89bf-aaf4bbdbe57a and 47dc5fb5-3787-48d6-b30e-c33c1e1744b0). The latter abstained on the requested window. Test-Versions verified single-version promotion and zero vectors for both deleted temporary versions.
- To repeat, install ReportLab and PyMuPDF in an isolated Python environment, run python scripts/adversarial.py from the root with .local present and then ./scripts/Test-Adversarial.ps1 on an idle synthetic stack. The script briefly activates the test policy and deletes only its own document.
- A prompt cannot enforce authorization. Grant scope, ownership checks and separate confirmation protect final actions. The model still decides whether to propose a draft. Single-sample resistance cannot prove universal prompt-injection safety.

## Reproducibility

Test-Recovery restored dependencies, built a clean copy, applied Foundation to a dedicated SQL Server 2019 LocalDB instance, checked 19 tables, four users, two orders and authenticated Mira. A COPY_ONLY backup with CHECKSUM passed VERIFYONLY and restored to a separate catalog. Test-IsolatedCompose initialized a fresh 768-dimensional cosine collection and imported all five sanitized JSON exports into separate n8n storage. The test containers and isolated SQL instance were stopped. Volumes, backups and databases were retained. The active default instance and original volumes were never reset.

Fresh-machine installation, binding new provider credentials, restoring the original encrypted n8n store and remote CI were not tested. Clean installs must supply their own Gemini credential. The isolated workflow check verified import and count. Authenticated execution was exercised on the original local instance only. See [operations](OPERATIONS.md) and [workflow setup](../automation/n8n/README.md).

## AI gate

[Complete report and three runs](EVALUATION.md). Final 18/20 task success, 17/20 exact tool sets, seven of nine expected policy answers grounded and seven of seven answered cases cited correctly. Median improved to 7.621 seconds, p95 remained 60.839 seconds. Two HTTP failures remain. Provider-level root cause cannot be reconstructed from the retained evidence. Retry only after reconciling action state. Do not promise immediate response or always-available chat.
