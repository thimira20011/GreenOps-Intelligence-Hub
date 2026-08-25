using GreenOps.Shared.Interfaces;

namespace GreenOps.Api;

public static class SciEndpoints
{
    public static void MapSciEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/sci").WithTags("SCI");

        group.MapGet("/summary", async (ISciCalculatorService sci) =>
        {
            var scores = await sci.GetSummaryAsync();
            return Results.Ok(new
            {
                scores,
                average = scores.Count > 0 ? scores.Average(s => s.SciValue) : 0,
                totalCarbonGCo2 = scores.Sum(s => s.EnergyKwh * s.CarbonIntensityGCo2PerKwh + s.EmbodiedCarbonGCo2),
                generatedAt = DateTimeOffset.UtcNow
            });
        })
        .WithSummary("Get SCI scores for all resources with aggregate stats");

        group.MapGet("/{resourceId}", async (string resourceId, ISciCalculatorService sci) =>
        {
            var score = await sci.CalculateAsync(resourceId);
            return Results.Ok(score);
        })
        .WithSummary("Calculate SCI score for a specific resource");

        group.MapGet("/{resourceId}/history", async (string resourceId, int limit, ISciCalculatorService sci) =>
        {
            var history = await sci.GetHistoryAsync(resourceId, Math.Clamp(limit, 1, 168)); // max 7 days hourly
            return Results.Ok(history);
        })
        .WithSummary("Get historical SCI scores for a resource");
    }
}
