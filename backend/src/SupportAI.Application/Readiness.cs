namespace SupportAI.Application;

public record Readiness(bool Sql, bool N8n, bool Qdrant)
{
    public bool Ready => Sql && N8n && Qdrant;
}

public interface IReadinessProbe
{
    Task<Readiness> CheckAsync(CancellationToken cancellationToken);
}
