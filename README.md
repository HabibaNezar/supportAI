# SupportAI

SupportAI is a local e-commerce support application for fictional retailer Orbit. A single Gemini agent combines live order and ticket data with policy retrieval. Customers review proposed actions before SQL Server commits a ticket. Staff manage a queue and administrators control policy versions, roles and operational visibility.

![Verified assistant session](docs/screenshots/assistant.png)

[Mobile orders](docs/screenshots/orders-mobile.png) · [Staff queue](docs/screenshots/agent.png) · [Document management](docs/screenshots/admin.png) · [Evaluation and limitations](docs/EVALUATION.md)

See [architecture](docs/ARCHITECTURE.md), [schema](docs/ERD.md), [learning guide](docs/LEARNING_GUIDE.md), [workflows](automation/n8n/README.md) and [progress](PROGRESS.md).

[Customer approval](docs/screenshots/review.png) · [Employee resolution](docs/screenshots/resolution.png) · [Final acceptance](docs/ACCEPTANCE.md)

## Verified development path

Start the existing containers with `docker compose start`. Run `./scripts/Start-Api.ps1` in PowerShell and `npm --prefix frontend/supportai-web start` in a second terminal. Use [the portal](http://localhost:4200) and [the readiness probe](http://localhost:5080/health/ready). The API script passes the local Qdrant key to the worker process. Run only one worker instance. See [operations](docs/OPERATIONS.md).

For a background API after dotnet build, run `pwsh -NoProfile -File scripts/Start-Api.ps1 -Background`. Shut down that recorded process with `./scripts/Stop-Api.ps1` when idle. Stop Angular with Ctrl+C. Only stop project containers when they are idle. Preserve volumes.

## First run on Windows

Use PowerShell 7, the .NET SDK in global.json, Node 24.24.0 with npm 11.6.2, Docker Desktop Linux containers and the existing default SQL Server instance. Run the [read-only checks](docs/LOCAL_SETUP.md) first. Only create the database on a fresh machine after confirming the target. Skip creation on the original laptop. Apply the Foundation migration on a new catalog.

```powershell
sqlcmd -S localhost -E -C -b -d master -Q "IF @@SERVICENAME = 'MSSQLSERVER' AND DB_ID('SupportAI_Dev') IS NULL EXEC('CREATE DATABASE [SupportAI_Dev]') ELSE THROW 50000, 'Unexpected instance or existing database', 1"
```

From the repository root, initialize secrets **once for fresh volumes only**. Preserve and back up the ignored .env. Restore its original key if reusing n8n storage. The script requires PowerShell 7.2+.

```powershell
./scripts/Initialize-Local.ps1
```

## Build and verify

```powershell
docker compose config --quiet
docker compose pull
docker compose up -d --wait --wait-timeout 480
docker compose ps
dotnet restore
dotnet build --no-restore
# On a fresh installation, finish service-key initialization below before tests.
dotnet test --no-build
Set-Location frontend/supportai-web
npm ci
npm run build
npm test -- --watch=false
Set-Location ../..
```

Finish application setup below before launching. In separate terminals run `./scripts/Start-Api.ps1` and `npm --prefix frontend/supportai-web start`. Visit http://localhost:4200/health and use Check again after service changes. The API serves http://localhost:5080/openapi/v1.json in Development.

```powershell
Invoke-RestMethod http://localhost:5080/health/live
Invoke-RestMethod http://localhost:5080/health/ready
Invoke-RestMethod http://127.0.0.1:5678/healthz/readiness
Invoke-RestMethod http://127.0.0.1:6333/readyz
```

Expect HTTP 200 and true readiness flags. To test a controlled outage on this dedicated stack only, stop Qdrant with `docker compose stop qdrant`, verify liveness stays 200 while readiness returns 503, then run `docker compose up -d --wait qdrant` and recheck. Stop foreground servers with Ctrl+C and use `docker compose stop` to preserve volumes. Never delete volumes as a troubleshooting step. Do not share resolved Compose configuration or credentials.

For repeatable live checks on a dedicated idle SupportAI development stack, run `./scripts/Test-Stack.ps1` from PowerShell 7 while the API and both containers are running. This briefly stops the project Qdrant service and restarts project n8n. It verifies random marker files inside both named mounts after restart and removes those markers. It never deletes volumes.

## Application setup after infrastructure

On a fresh installation with n8n owner configured, run scripts/Initialize-ServiceKeys.ps1 once. Preserve existing User Secrets. Restore local tools with `dotnet tool restore`. Set `$env:ASPNETCORE_ENVIRONMENT='Development'` and run `dotnet ef database update -p backend/src/SupportAI.Infrastructure -s backend/src/SupportAI.API` against SupportAI_Dev. Set `$env:Demo__Seed='true'` for the first development API launch only. Demo identities use mira, omar, agent and admin at @supportai.test with the generated Demo:Password in local User Secrets. Never paste the value in a report.

Use the [current workflow instructions](automation/n8n/README.md). Open /login or /health on port 4200. Run `./scripts/Test-Portal.ps1 -Chat` with the stack running to create synthetic records and exercise authorization, live Gemini tools and confirmation. Omit -Chat to skip Gemini. The script writes demo tickets in either mode.


