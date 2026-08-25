using Azure;
using Azure.AI.OpenAI;
using GreenOps.Shared.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenAI.Chat;

namespace GreenOps.CodeAnalyzer;

/// <summary>
/// Sends flagged code snippets to Azure OpenAI (GPT-4o) for natural language
/// refactoring recommendations. Falls back to built-in recommendations when
/// Azure OpenAI is not configured or unavailable.
/// </summary>
public class AzureOpenAiAdvisor(IConfiguration config, ILogger<AzureOpenAiAdvisor> logger)
{
    private static readonly Dictionary<string, string> FallbackRecommendations = new()
    {
        ["GO001"] = "Replace Thread.Sleep(ms) with 'await Task.Delay(ms, cancellationToken)'. This releases the thread back to the pool during the wait, reducing CPU contention by up to 15% under load.",
        ["GO002"] = "Add .ConfigureAwait(false) to awaited calls in library code: 'await someTask.ConfigureAwait(false)'. This prevents unnecessary context switches, improving throughput by ~8%.",
        ["GO003"] = "Replace '.Wait()' or '.Result' with 'await'. These calls block the current thread synchronously, wasting a thread-pool slot. Refactoring to async/await can improve throughput by 20%.",
        ["GO004"] = "Declare a StringBuilder before the loop: 'var sb = new StringBuilder();', append inside with 'sb.Append()', then call 'sb.ToString()' once. This changes O(n²) string allocations to O(n).",
        ["GO005"] = "Wrap in 'using var resource = new YourType();' — guarantees Dispose() on all exit paths including exceptions, preventing handle and memory leaks.",
        ["GO006"] = "Pass a CancellationToken and call 'cancellationToken.ThrowIfCancellationRequested()' at the start of each iteration to support graceful shutdown.",
    };

    public async Task<string> GetRecommendationAsync(CodeIssue issue, CancellationToken ct = default)
    {
        var endpoint = config["AzureOpenAI:Endpoint"];
        var deploymentName = config["AzureOpenAI:DeploymentName"] ?? "gpt-4o";
        var apiKey = config["AzureOpenAI:ApiKey"];

        // Fall back gracefully if not configured
        if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(apiKey))
        {
            logger.LogDebug("Azure OpenAI not configured — using built-in recommendation for {RuleId}", issue.RuleId);
            return GetFallback(issue.RuleId);
        }

        try
        {
            var client = new AzureOpenAIClient(new Uri(endpoint), new AzureKeyCredential(apiKey));
            var chatClient = client.GetChatClient(deploymentName);

            var messages = new List<ChatMessage>
            {
                new SystemChatMessage(
                    "You are a senior .NET performance engineer. Provide concise, actionable refactoring " +
                    "advice in 2-3 sentences. Always mention the expected CPU or memory improvement percentage."),
                new UserChatMessage(
                    $"Rule: {issue.RuleId} — {issue.Title}\n" +
                    $"Problem: {issue.Description}\n" +
                    $"Code: {issue.CodeSnippet}\n\n" +
                    "Give a specific refactoring recommendation with expected performance improvement.")
            };

            var options = new ChatCompletionOptions
            {
                MaxOutputTokenCount = 200,
                Temperature = 0.3f,
            };

            var response = await chatClient.CompleteChatAsync(messages, options, ct);
            var text = response.Value.Content[0].Text?.Trim();

            if (!string.IsNullOrWhiteSpace(text))
            {
                logger.LogDebug("Azure OpenAI recommendation received for {RuleId}", issue.RuleId);
                return text;
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning("Azure OpenAI call failed ({Message}), using built-in recommendation", ex.Message);
        }

        return GetFallback(issue.RuleId);
    }

    private static string GetFallback(string ruleId)
        => FallbackRecommendations.TryGetValue(ruleId, out var rec) ? rec
           : "Review this code pattern and apply standard .NET performance best practices.";
}
