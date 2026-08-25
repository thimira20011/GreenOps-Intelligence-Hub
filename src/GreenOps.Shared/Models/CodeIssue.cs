namespace GreenOps.Shared.Models;

public enum IssueSeverity { Info, Warning, Critical }

/// <summary>
/// A performance or sustainability issue found by the code analyzer.
/// </summary>
public class CodeIssue
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string RuleId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public int LineNumber { get; set; }
    public string CodeSnippet { get; set; } = string.Empty;
    public string AiRecommendation { get; set; } = string.Empty;

    /// <summary>Estimated CPU/memory reduction if this issue is fixed (0–100).</summary>
    public int EstimatedImprovementPercent { get; set; }

    public IssueSeverity Severity { get; set; }
    public DateTimeOffset DetectedAt { get; set; } = DateTimeOffset.UtcNow;
}
