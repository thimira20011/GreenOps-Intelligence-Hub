using GreenOps.Shared.Data;
using GreenOps.Shared.Interfaces;
using GreenOps.Shared.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GreenOps.CodeAnalyzer;

/// <summary>
/// Roslyn-based static code analyzer that detects .NET performance anti-patterns
/// known to cause unnecessary compute overhead.
/// </summary>
public class CodeAnalyzerService(
    GreenOpsDbContext db,
    AzureOpenAiAdvisor aiAdvisor,
    ILogger<CodeAnalyzerService> logger) : ICodeAnalyzerService
{
    public async Task<IReadOnlyList<CodeIssue>> AnalyzeAsync(
        string sourceCode, string fileName = "snippet.cs", CancellationToken ct = default)
    {
        logger.LogInformation("Analyzing {File} ({Chars} chars)", fileName, sourceCode.Length);

        var tree = CSharpSyntaxTree.ParseText(sourceCode, path: fileName, cancellationToken: ct);
        var root = await tree.GetRootAsync(ct);

        var issues = new List<CodeIssue>();

        issues.AddRange(DetectSyncOverAsync(root, fileName));
        issues.AddRange(DetectMissingConfigureAwait(root, fileName));
        issues.AddRange(DetectTaskWaitOrResult(root, fileName));
        issues.AddRange(DetectStringConcatInLoop(root, fileName));
        issues.AddRange(DetectMissingUsing(root, fileName));
        issues.AddRange(DetectUnboundedLoop(root, fileName));

        // Enrich top issues with AI recommendations
        var topIssues = issues.OrderByDescending(i => i.Severity).Take(5).ToList();
        foreach (var issue in topIssues)
        {
            issue.AiRecommendation = await aiAdvisor.GetRecommendationAsync(issue, ct);
        }

        if (issues.Count > 0)
        {
            db.CodeIssues.AddRange(issues);
            await db.SaveChangesAsync(ct);
        }

        logger.LogInformation("Found {Count} issues in {File}", issues.Count, fileName);
        return issues;
    }

    public async Task<IReadOnlyList<CodeIssue>> GetRecentIssuesAsync(int limit = 50, CancellationToken ct = default)
        => await db.CodeIssues
            .OrderByDescending(i => i.DetectedAt)
            .Take(limit)
            .ToListAsync(ct);

    // ── Roslyn Analysis Rules ──────────────────────────────────────────────────

    private static IEnumerable<CodeIssue> DetectSyncOverAsync(SyntaxNode root, string file)
    {
        // Detect Thread.Sleep inside async methods — should use await Task.Delay
        return root.DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .Where(n => n.ToString().Contains("Thread.Sleep"))
            .Select(n => new CodeIssue
            {
                RuleId = "GO001",
                Title = "Thread.Sleep in async context",
                Description = "Thread.Sleep blocks the calling thread. Use 'await Task.Delay()' inside async methods to release the thread back to the pool.",
                FilePath = file,
                LineNumber = n.GetLocation().GetLineSpan().StartLinePosition.Line + 1,
                CodeSnippet = n.ToString(),
                Severity = IssueSeverity.Critical,
                EstimatedImprovementPercent = 15
            });
    }

    private static IEnumerable<CodeIssue> DetectMissingConfigureAwait(SyntaxNode root, string file)
    {
        // Detect 'await expr' without .ConfigureAwait(false) in library code
        return root.DescendantNodes()
            .OfType<AwaitExpressionSyntax>()
            .Where(n =>
            {
                var expr = n.Expression.ToString();
                return !expr.Contains("ConfigureAwait") && !expr.Contains("Task.Delay");
            })
            .Select(n => new CodeIssue
            {
                RuleId = "GO002",
                Title = "Missing ConfigureAwait(false)",
                Description = "Awaiting without ConfigureAwait(false) can cause unnecessary context switches and potential deadlocks in library code.",
                FilePath = file,
                LineNumber = n.GetLocation().GetLineSpan().StartLinePosition.Line + 1,
                CodeSnippet = n.ToString(),
                Severity = IssueSeverity.Warning,
                EstimatedImprovementPercent = 8
            });
    }

    private static IEnumerable<CodeIssue> DetectTaskWaitOrResult(SyntaxNode root, string file)
    {
        // Detect .Wait() or .Result on tasks — these block threads
        return root.DescendantNodes()
            .OfType<MemberAccessExpressionSyntax>()
            .Where(n => n.Name.Identifier.Text is "Wait" or "Result")
            .Select(n => new CodeIssue
            {
                RuleId = "GO003",
                Title = "Blocking Task.Wait() or .Result call",
                Description = "Calling .Wait() or .Result blocks the current thread. This wastes CPU resources and can cause deadlocks. Use 'await' instead.",
                FilePath = file,
                LineNumber = n.GetLocation().GetLineSpan().StartLinePosition.Line + 1,
                CodeSnippet = n.ToString(),
                Severity = IssueSeverity.Critical,
                EstimatedImprovementPercent = 20
            });
    }

    private static IEnumerable<CodeIssue> DetectStringConcatInLoop(SyntaxNode root, string file)
    {
        // Detect string += inside for/foreach/while loops
        var loops = root.DescendantNodes()
            .Where(n => n is ForStatementSyntax or ForEachStatementSyntax or WhileStatementSyntax);

        return loops.SelectMany(loop =>
            loop.DescendantNodes()
                .OfType<AssignmentExpressionSyntax>()
                .Where(a =>
                    a.Kind() == SyntaxKind.AddAssignmentExpression &&
                    a.Left is IdentifierNameSyntax)
                .Select(a => new CodeIssue
                {
                    RuleId = "GO004",
                    Title = "String concatenation in loop",
                    Description = "Using '+=' for string concatenation inside a loop creates a new string object on every iteration. Use StringBuilder for O(1) append performance.",
                    FilePath = file,
                    LineNumber = a.GetLocation().GetLineSpan().StartLinePosition.Line + 1,
                    CodeSnippet = a.ToString(),
                    Severity = IssueSeverity.Warning,
                    EstimatedImprovementPercent = 12
                }));
    }

    private static IEnumerable<CodeIssue> DetectMissingUsing(SyntaxNode root, string file)
    {
        // Detect 'new XxxStream(' or 'new SqlConnection(' without using/disposal
        var disposablePatterns = new[] { "Stream", "Connection", "Reader", "Writer", "Client", "Context" };

        return root.DescendantNodes()
            .OfType<ObjectCreationExpressionSyntax>()
            .Where(n =>
            {
                var typeName = n.Type.ToString();
                return disposablePatterns.Any(p => typeName.EndsWith(p)) &&
                       n.Parent is not UsingStatementSyntax &&
                       n.Parent is not LocalDeclarationStatementSyntax { UsingKeyword.RawKind: not 0 };
            })
            .Select(n => new CodeIssue
            {
                RuleId = "GO005",
                Title = "Potential resource leak — missing using",
                Description = $"'{n.Type}' likely implements IDisposable. Wrap in a 'using' statement or 'using var' declaration to ensure timely resource disposal.",
                FilePath = file,
                LineNumber = n.GetLocation().GetLineSpan().StartLinePosition.Line + 1,
                CodeSnippet = n.ToString(),
                Severity = IssueSeverity.Warning,
                EstimatedImprovementPercent = 10
            });
    }

    private static IEnumerable<CodeIssue> DetectUnboundedLoop(SyntaxNode root, string file)
    {
        // Detect while(true) loops with no CancellationToken.ThrowIfCancellationRequested
        return root.DescendantNodes()
            .OfType<WhileStatementSyntax>()
            .Where(n =>
            {
                var condition = n.Condition.ToString();
                var body = n.Statement.ToString();
                return (condition == "true" || condition == "!false") &&
                       !body.Contains("CancellationToken") &&
                       !body.Contains("stoppingToken") &&
                       !body.Contains("break");
            })
            .Select(n => new CodeIssue
            {
                RuleId = "GO006",
                Title = "Unbounded loop without cancellation support",
                Description = "An infinite 'while(true)' loop with no CancellationToken check can prevent graceful shutdown and waste CPU cycles.",
                FilePath = file,
                LineNumber = n.GetLocation().GetLineSpan().StartLinePosition.Line + 1,
                CodeSnippet = n.Condition.ToString(),
                Severity = IssueSeverity.Warning,
                EstimatedImprovementPercent = 5
            });
    }
}
