using GreenOps.Shared.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace GreenOps.ResourceMonitor;

/// <summary>
/// Background polling service that collects resource metrics every 60 seconds.
/// </summary>
public class ResourcePollingBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<ResourcePollingBackgroundService> logger) : BackgroundService
{
    private readonly TimeSpan _pollInterval = TimeSpan.FromSeconds(60);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Resource polling service started. Poll interval: {Interval}s", _pollInterval.TotalSeconds);

        // Initial delay to let the app fully start
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var monitor = scope.ServiceProvider.GetRequiredService<IResourceMonitorService>();
                var metrics = await monitor.GetLatestMetricsAsync(stoppingToken);
                logger.LogInformation("Collected metrics for {Count} resources", metrics.Count);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error during resource metric collection cycle");
            }

            await Task.Delay(_pollInterval, stoppingToken);
        }

        logger.LogInformation("Resource polling service stopped");
    }
}
