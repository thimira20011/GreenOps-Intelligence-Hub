using GreenOps.Shared.Interfaces;

namespace GreenOps.Api;

public static class ResourceEndpoints
{
    public static void MapResourceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/resources").WithTags("Resources");

        group.MapGet("/", async (IResourceMonitorService monitor) =>
        {
            var metrics = await monitor.GetLatestMetricsAsync();
            return Results.Ok(metrics);
        })
        .WithSummary("Get latest metrics for all monitored resources");

        group.MapGet("/{resourceId}", async (string resourceId, IResourceMonitorService monitor) =>
        {
            var metric = await monitor.GetMetricByResourceIdAsync(resourceId);
            return metric is null
                ? Results.NotFound(new { error = $"Resource '{resourceId}' not found" })
                : Results.Ok(metric);
        })
        .WithSummary("Get latest metric for a specific resource");
    }
}
