# Local development and Codex ↔ n8n connection

## Development topology

Run Angular (4200) and ASP.NET Core (5080) on Windows. Only the API connects to the existing default SQL Server instance at `localhost` using Windows Authentication. Use a dedicated `SupportAI_Dev` catalog. The owner reports SQL Server 2025 Standard Developer 17.0.1165.4, service MSSQLSERVER. Never change instance settings, stop services, enable TCP, publish a database port or modify unrelated databases. If a catalog with the proposed name exists, verify ownership before reuse. Apply the Foundation migration on fresh installations.

Compose runs only n8n (127.0.0.1:5678) and Qdrant (127.0.0.1:6333) with separate named volumes. Keep n8n metadata in its own SQLite store and preserve the secret encryption key across restarts. Pin image versions and verify persistence without deleting volumes. Notification delivery uses the local file mailbox. The owner reports Docker storage on E: and Resource Saver after five idle minutes. Allow time for engine wake-up.

Use `http://qdrant:6333` within Compose. The published workflows call the host API via `host.docker.internal:5080`. The API remains loopback-bound. Container localhost refers to that container. Keep cloud workflows untouched and avoid public tunnels.

## Read-only prerequisite checks

Run in Windows PowerShell under the Windows account intended for development. Repeat in the implementation session to check that it has equivalent access.

```powershell
docker info --format '{{.ServerVersion}} {{.OSType}} {{.Architecture}} {{.MemTotal}}'
Get-PSDrive C,D,E | Select-Object Name,Free
(Get-Counter '\Memory\Available MBytes').CounterSamples.CookedValue
sqlcmd -S localhost -E -C -b -l 5 -d master -W -Q "SET NOCOUNT ON; SELECT @@SERVICENAME AS InstanceName, SERVERPROPERTY('ProductVersion') AS ProductVersion, SERVERPROPERTY('Edition') AS Edition, HAS_PERMS_BY_NAME('master','DATABASE','CREATE DATABASE') AS CreateInMaster, HAS_PERMS_BY_NAME(NULL,NULL,'CREATE ANY DATABASE') AS CreateAnyDb, HAS_PERMS_BY_NAME(NULL,NULL,'ALTER ANY DATABASE') AS AlterAnyDb, DB_ID('SupportAI_Dev') AS ExistingDbId;"
```

Expect a Linux engine with nonzero memory, sufficient free resources, MSSQLSERVER and at least one permission flag equal to 1. A null ID can also mean limited metadata visibility. Never overwrite an existing catalog. The local sqlcmd check uses -C to trust the local server certificate for that connection only. Do not grant additional privileges or weaken host security to resolve a restricted session.

## Local owner and MCP setup after n8n starts

1. Check that `http://localhost:5678/healthz/readiness` returns 200. Open `http://localhost:5678` and complete first-run owner registration privately. On an existing volume sign in with the existing owner account.
2. Confirm this is the dedicated local instance. Open Instance settings → Instance-level MCP and enable access. Choose Connection details → Connect. Copy the displayed server URL ending in `/mcp-server/http`. Prefer OAuth. Keep workflow access limited to SupportAI development. No workflows are needed in M1.
3. Check for an existing client entry before registering. Use a distinct name such as `supportai-local` to avoid replacing an unrelated connection. Choose one authentication method below.

For Codex CLI, OAuth (if supported and callback succeeds):
```powershell
codex mcp add supportai-local --url "<SERVER_URL_FROM_N8N>"
codex mcp login supportai-local
codex mcp list
```
For API token fallback, use n8n MCP token (not ordinary REST API key) via a local environment variable. Example user-scoped Codex configuration, merge rather than overwrite `%USERPROFILE%\.codex\config.toml`:
```toml
[mcp_servers.supportai-local]
url = "<SERVER_URL_FROM_N8N>"
bearer_token_env_var = "SUPPORTAI_N8N_MCP_TOKEN"
```
Set environment variable securely in the process that launches Codex; restart client if needed. Do not paste secrets into chat or the repo. Local HTTP may work depending on client/server/auth configuration; prefer copied URL and supported secure transport. If OAuth fails locally use documented token authentication where supported; do not disable security controls. Codex app/IDE may expose MCP configuration UI; follow its settings and restart, or CLI/config if shared. If MCP build tools are missing, verify version and permissions; use documented workflow JSON export/import or REST API with approval instead.

First prompt after connection: “Read-only: discover the n8n MCP tools, confirm server connectivity and whether workflow create/edit/test capabilities are available. Do not create, execute, publish, modify or delete anything.” Listing config alone is not proof the server is connected.

## Documentation
- n8n MCP overview and setup: https://docs.n8n.io/advanced-ai/mcp/accessing-n8n-mcp-server/ (may redirect to newer Connect section)
- Current n8n official client examples: https://github.com/n8n-io/n8n-docs/blob/main/docs/connect/connect-to-n8n-mcp-server/mcp-client-examples.md
- Codex MCP configuration: https://learn.chatgpt.com/docs/extend/mcp
- Codex repository guidance: https://developers.openai.com/cookbook/examples/codex/iterating-development-workflows-with-codex
- n8n documentation: https://docs.n8n.io/

