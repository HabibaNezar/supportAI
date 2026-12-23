# Local architecture

```mermaid
flowchart LR
    UI[Angular] -->|JWT| API[ASP.NET Core]
    API --> SQL[(SupportAI_Dev)]
    API -->|Authenticated webhook| Chat[n8n agent]
    Chat --> Gemini
    Chat -->|Service key + grant| API
    API -->|Active versions only| Q[(Qdrant)]
    API -->|PDF or text| Ingest[n8n extraction and embedding]
    Ingest --> Gemini
    SQL -->|Outbox| Worker[API dispatcher]
    Worker --> Notify[n8n notification]
    Notify -->|Event ID| API
    API --> Mail[Local mail directory]
```

Angular calls the Windows API over loopback. The API composition root wires Application contracts to Infrastructure. Application references Domain. Domain has no project dependencies. The Windows identity opening the API process determines SQL access. Development trusts the local SQL certificate only in the development configuration. No SQL password or database port mapping is needed.

The public development probe returns only booleans. Liveness has no dependency checks. Readiness runs a SQL query and two local HTTP checks concurrently under a five-second budget. The UI treats an unreachable API as unknown, separately from a valid 503 with failed services. A readiness failure describes the complete development stack. Future non-AI business endpoints should remain usable during AI outages.

SQL Server remains authoritative. n8n keeps its own SQLite metadata and encryption key. Qdrant is a rebuildable index. Only n8n and Qdrant use Compose. See [logical ERD](ERD.md) and [local setup](LOCAL_SETUP.md).
