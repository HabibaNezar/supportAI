using SupportAI.Application;

public class ReadinessTests
{
    [Theory]
    [InlineData(true, true, true, true)]
    [InlineData(false, true, true, false)]
    [InlineData(true, false, true, false)]
    [InlineData(true, true, false, false)]
    public void RequiresAllServices(bool sql, bool n8n, bool qdrant, bool expected)
        => Assert.Equal(expected, new Readiness(sql, n8n, qdrant).Ready);
}
