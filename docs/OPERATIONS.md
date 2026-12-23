# Local runbook

Run from PowerShell 7 at the project root. Use the installed Windows SQL instance and the single SupportAI_Dev catalog. Use localhost only. The development API trusts the local database certificate. Do not expose this topology on a public interface.

## Start and validate

1. Check MSSQLSERVER, Docker Desktop and available memory. Start the existing containers with docker compose start. Use docker compose up -d --wait --wait-timeout 480 for fresh volumes.
2. Follow the README for initial migrations, secrets and demo seeding. Import only current exports from automation/n8n/workflows on a fresh n8n instance. Rebind credentials and link the error workflow before publishing locally.
3. Run ./scripts/Start-Api.ps1 and npm --prefix frontend/supportai-web start in separate terminals. Check /health/ready on port 5080. This checks service reachability only. For example a Gemini timeout can occur while readiness is green.
4. Run ./scripts/Test-Knowledge.ps1 to index or reuse the two test policies. Use only a dedicated synthetic workspace. The script activates matching demo documents. Run ./scripts/Test-Portal.ps1 -Chat for the ticket scenario. Both scripts use the project User Secrets file without printing the password.
5. From frontend/supportai-web run node e2e.mjs --complete with Edge installed. From the root run ./scripts/Evaluate.ps1 -Run study01 separately, choosing a new run name each time. Live runs consume provider quota and write demo records. A 502 can follow the 60 second workflow deadline. Avoid concurrent evaluation on low memory machines.
6. For build artifacts run dotnet publish backend/src/SupportAI.API -c Release -o .local/publish and npm --prefix frontend/supportai-web run build. The Angular browser output requires fallback to index.html for deep links. It targets localhost:5080. Preserve the localhost:4200 origin. Development launch profiles and User Secrets do not automatically transfer to a deployed server.

## Demo

Sign in as Mira. Ask “Check SA-1024 and use the shipping policy to explain when I can request a carrier trace.” Compare the expected date on My orders with the cited delivery policy. Ask “Prepare a delivery complaint for order SA-1024 and ask support to investigate.” Review the text. Confirm once and check My tickets. Sign in as agent, claim the case, review the conversation, comment, start work and resolve it. As admin inspect Agent activity and document versions. Verify a new file under %LOCALAPPDATA%/SupportAI/mail. This is an offline test mailbox. No external mail is sent.

## Recovery

Stop the API before a consistent backup. Use SQL Server backup with CHECKSUM on SupportAI_Dev to an access-controlled location and verify the backup with RESTORE VERIFYONLY. Preserve %LOCALAPPDATA%/SupportAI/policies and the local mailbox together with SQL. Stop the project containers before snapshotting their named volumes. Store the n8n encryption key separately in secure storage. Back up the project User Secrets securely. Never place these backups in Git.

Restore to an isolated development machine first. Verify catalog name and migration history before applying migrations. Restore n8n volume with its matching original key. Restore Qdrant with its API key or rebuild by uploading the original policy PDFs as new versions and activating them after indexing. Review stale outbox Processing and Unknown rows against local event filenames before replay. Verify readiness, logins, policy search and ticket isolation.

Run pwsh -NoProfile -File scripts/Test-Recovery.ps1 to exercise a clean source copy, fresh LocalDB, synthetic seed and login, SQL backup, checksum verification and restoration to a second catalog. Run pwsh -NoProfile -File scripts/Test-IsolatedCompose.ps1 separately for a new Compose project with dedicated volumes, a loopback Qdrant collection and n8n CLI imports. Both tests retain their isolated storage. These are same-host drills using existing SDKs, caches and container images. They do not restore a live encrypted n8n volume or test cloud credential provisioning.

## API map

| Route family | Access and contract |
|---|---|
| POST /api/auth/register and /login | Email, password and registration name. Login returns a 45 minute bearer token. |
| /api/chat/conversations | Customer GET list or POST empty object. GET or POST /{id}/messages using message text. |
| /api/orders | Customer GET list and /{id}. Foreign IDs return 404. |
| /api/tickets | Customer POST title and description. Customers and staff GET queue and /{id}. POST /{id}/claim, priority, category, comments or status with value and current base64 version. |
| /api/ticket-drafts/{id} | Customer POST confirm or reject. Confirmation returns the original ticket ID on replay. |
| /api/documents | Admin GET or multipart POST file. POST /{id}/activate, retire or retry. DELETE /{id} retires before cleanup. |
| /api/admin | GET overview and users. PUT users/{id}/role with role. Self changes blocked. |
| /internal/agent/{tool} | Service header plus temporary delegation. No confirmation operation. |
| /internal/notifications and /internal/errors | Service header required. Local event ID and sanitized failure metadata respectively. |

See /openapi/v1.json in Development. Browser authentication is in memory. Refreshing the tab requires login again.
