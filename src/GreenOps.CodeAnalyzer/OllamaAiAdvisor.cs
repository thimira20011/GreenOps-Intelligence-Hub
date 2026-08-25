using GreenOps.Shared.Models;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace GreenOps.CodeAnalyzer;

/// <summary>
/// Sends flagged code snippets to a locally running Ollama instance (free, no API key needed)
/// to get natural language refactoring recommendations.
/// Falls back to built-in recommendations if Ollama is unavailable.
/// </summary>
public class OllamaAiAdvisor(HttpClient http, ILogger<OllamaAiAdvisor> logger)
{
    private const string OllamaModel = "llama3.2"; // or "codellama", "qwen2.5-coder"
    private const int MaxTokens = 256;

    private static readonly Dictionary<string, string> FallbackRecommendations = new()
    {
        ["GO001"] = "Replace Thread.Sleep(ms) with 'await Task.Delay(ms, cancellationToken)'. This keeps the thread pool free to handle other requests, reducing CPU contention by up to 15%.",
        ["GO002"] = "Add .ConfigureAwait(false) to all awaited calls in library code: 'await someTask.ConfigureAwait(false)'. This prevents unnecessary context switches, improving throughput by ~8%.",
        ["GO003"] = "Replace '.Wait()' or '.Result' with 'await'. If you must call from synchronous code, use '.GetAwaiter().GetResult()' as a last resort, but prefer refactoring the call site to be async.",
        ["GO004"] = "Declare a StringBuilder before the loop: 'var sb = new StringBuilder();', then use 'sb.Append()' inside. Call 'sb.ToString()' once after the loop. This reduces GC pressure significantly.",
        ["GO005"] = "Wrap in a using declaration: 'using var resource = new YourType();' — this guarantees Dispose() is called even if an exception is thrown, preventing memory and handle leaks.",
        ["GO006"] = "Pass a CancellationToken into the loop and call 'cancellationToken.ThrowIfCancellationRequested()' at the top of each iteration to support graceful shutdown.",
    };

    public async Task<string> GetRecommendationAsync(CodeIssue issue, CancellationToken ct = default)
    {
        try
        {
            var prompt = $"""
                You are a .NET performance expert. A code analysis tool found this issue:

                Rule: {issue.RuleId} — {issue.Title}
                Problem: {issue.Description}
                Code: {issue.CodeSnippet}

                Provide a concise, specific refactoring recommendation in 2-3 sentences.
                Mention the expected performance improvement (CPU/memory/throughput).
                """;

            var request = new
            {
                model = OllamaModel,
                prompt,
                stream = false,
                options = new { num_predict = MaxTokens }
            };

            var response = await http.PostAsJsonAsync("api/generate", request, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogDebug("Ollama returned {Status}, using fallback recommendation", response.StatusCode);
                return GetFallback(issue.RuleId);
            }

            var result = await response.Content.ReadFromJsonAsync<OllamaResponse>(cancellationToken: ct);
            return result?.Response?.Trim() ?? GetFallback(issue.RuleId);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogDebug("Ollama unavailable ({Message}), using built-in recommendation", ex.Message);
            return GetFallback(issue.RuleId);
        }
    }

    private static string GetFallback(string ruleId)
        => FallbackRecommendations.TryGetValue(ruleId, out var rec) ? rec
           : "Review this code pattern and apply standard .NET performance best practices.";

    private sealed record OllamaResponse(string Response);
}
