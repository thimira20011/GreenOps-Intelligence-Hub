using GreenOps.Shared.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace GreenOps.Api;

public record AnalyzeRequest(string SourceCode, string FileName = "snippet.cs");

public static class AnalyzerEndpoints
{
    public static void MapAnalyzerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/analyze").WithTags("Code Analyzer");

        group.MapPost("/", async ([FromBody] AnalyzeRequest req, ICodeAnalyzerService analyzer) =>
        {
            if (string.IsNullOrWhiteSpace(req.SourceCode))
                return Results.BadRequest(new { error = "SourceCode is required" });

            var issues = await analyzer.AnalyzeAsync(req.SourceCode, req.FileName);
            return Results.Ok(new
            {
                fileName = req.FileName,
                issueCount = issues.Count,
                criticalCount = issues.Count(i => i.Severity == GreenOps.Shared.Models.IssueSeverity.Critical),
                warningCount = issues.Count(i => i.Severity == GreenOps.Shared.Models.IssueSeverity.Warning),
                estimatedImprovementPercent = issues.Count > 0 ? issues.Max(i => i.EstimatedImprovementPercent) : 0,
                issues,
                analyzedAt = DateTimeOffset.UtcNow
            });
        })
        .WithSummary("Analyze C# source code for performance and sustainability issues");

        group.MapGet("/history", async (int limit, ICodeAnalyzerService analyzer) =>
        {
            var issues = await analyzer.GetRecentIssuesAsync(Math.Clamp(limit, 1, 200));
            return Results.Ok(issues);
        })
        .WithSummary("Get recently detected code issues");
    }
}
