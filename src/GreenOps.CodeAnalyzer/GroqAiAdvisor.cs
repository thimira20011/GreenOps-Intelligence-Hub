using GreenOps.Shared.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GreenOps.CodeAnalyzer;

/// <summary>
/// Sends flagged code snippets to Groq's API (free tier, OpenAI-compatible)
/// for ultra-fast LLaMA-powered refactoring recommendations.
/// Falls back to built-in recommendations when not configured.
/// Get a free API key at: https://console.groq.com
/// </summary>
public class GroqAiAdvisor(HttpClient http, IConfiguration config, ILogger<GroqAiAdvisor> logger)
{
    private const string GroqBaseUrl = "https://api.groq.com/openai/v1/chat/completions";
    private const string DefaultModel = "llama-3.3-70b-versatile"; // fast + smart

    private static readonly Dictionary<string, string> FallbackRecommendations = new()
    {
        ["GO001"] = "Replace Thread.Sleep(ms) with 'await Task.Delay(ms, cancellationToken)'. This releases the thread back to the pool during the wait, reducing CPU contention by up to 15% under load.",
        ["GO002"] = "Add .ConfigureAwait(false) to awaited calls in library code: 'await someTask.ConfigureAwait(false)'. This prevents unnecessary context switches, improving throughput by ~8%.",
        ["GO003"] = "Replace '.Wait()' or '.Result' with 'await'. These calls block the current thread synchronously, wasting a thread-pool slot. Refactoring to async/await can improve throughput by up to 20%.",
        ["GO004"] = "Declare a StringBuilder before the loop: 'var sb = new StringBuilder();', append inside with 'sb.Append()', then call 'sb.ToString()' once after. This changes O(n²) string allocations to O(n).",
        ["GO005"] = "Wrap in 'using var resource = new YourType();' — guarantees Dispose() on all exit paths including exceptions, preventing handle and memory leaks.",
        ["GO006"] = "Pass a CancellationToken and call 'cancellationToken.ThrowIfCancellationRequested()' at the top of each iteration to support graceful shutdown.",
    };

    public async Task<string> GetRecommendationAsync(CodeIssue issue, CancellationToken ct = default)
    {
        var apiKey = config["Groq:ApiKey"];

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            logger.LogDebug("Groq API key not configured — using built-in recommendation for {RuleId}", issue.RuleId);
            return GetFallback(issue.RuleId);
        }

        try
        {
            var model = config["Groq:Model"] ?? DefaultModel;

            var requestBody = new
            {
                model,
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content = "You are a senior .NET performance engineer. Provide concise, actionable refactoring advice in 2-3 sentences. Always mention the expected CPU or memory improvement percentage."
                    },
                    new
                    {
                        role = "user",
                        content = $"Rule: {issue.RuleId} — {issue.Title}\n" +
                                  $"Problem: {issue.Description}\n" +
                                  $"Code: {issue.CodeSnippet}\n\n" +
                                  "Give a specific refactoring recommendation with expected performance improvement."
                    }
                },
                max_tokens = 200,
                temperature = 0.3
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, GroqBaseUrl);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            request.Content = JsonContent.Create(requestBody);

            var response = await http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(ct);
                logger.LogWarning("Groq API returned {Status}: {Error}", response.StatusCode, error);
                return GetFallback(issue.RuleId);
            }

            var json = await response.Content.ReadFromJsonAsync<GroqResponse>(cancellationToken: ct);
            var text = json?.Choices?.FirstOrDefault()?.Message?.Content?.Trim();

            if (!string.IsNullOrWhiteSpace(text))
            {
                logger.LogDebug("Groq recommendation received for {RuleId} using {Model}", issue.RuleId, model);
                return text;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogWarning("Groq API call failed ({Message}), using built-in recommendation", ex.Message);
        }

        return GetFallback(issue.RuleId);
    }

    private static string GetFallback(string ruleId)
        => FallbackRecommendations.TryGetValue(ruleId, out var rec) ? rec
           : "Review this code pattern and apply standard .NET performance best practices.";

    // ── Groq response DTOs (OpenAI-compatible format) ──────────────────────
    private sealed record GroqResponse(
        [property: JsonPropertyName("choices")] List<GroqChoice>? Choices);

    private sealed record GroqChoice(
        [property: JsonPropertyName("message")] GroqMessage? Message);

    private sealed record GroqMessage(
        [property: JsonPropertyName("content")] string? Content);
}
