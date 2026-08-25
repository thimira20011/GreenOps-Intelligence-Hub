using GreenOps.Shared.Models;

namespace GreenOps.Shared.Interfaces;

public interface IResourceMonitorService
{
    Task<IReadOnlyList<ResourceMetric>> GetLatestMetricsAsync(CancellationToken ct = default);
    Task<ResourceMetric?> GetMetricByResourceIdAsync(string resourceId, CancellationToken ct = default);
}

public interface ISciCalculatorService
{
    Task<SciScore> CalculateAsync(string resourceId, CancellationToken ct = default);
    Task<IReadOnlyList<SciScore>> GetSummaryAsync(CancellationToken ct = default);
    Task<IReadOnlyList<SciScore>> GetHistoryAsync(string resourceId, int limit = 24, CancellationToken ct = default);
}

public interface ICodeAnalyzerService
{
    Task<IReadOnlyList<CodeIssue>> AnalyzeAsync(string sourceCode, string fileName = "snippet.cs", CancellationToken ct = default);
    Task<IReadOnlyList<CodeIssue>> GetRecentIssuesAsync(int limit = 50, CancellationToken ct = default);
}
