using Azure.Identity;
using Azure.Monitor.Query;
using Azure.Monitor.Query.Models;
using Azure.ResourceManager;
using Azure.ResourceManager.Compute;
using GreenOps.Shared.Data;
using GreenOps.Shared.Interfaces;
using GreenOps.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GreenOps.ResourceMonitor;

/// <summary>
/// Queries Azure Monitor for real compute resource metrics.
/// Used when GREENOPS_MODE != "demo" and Azure credentials are available.
/// </summary>
public class AzureResourceMonitorService(
    GreenOpsDbContext db,
    ILogger<AzureResourceMonitorService> logger) : IResourceMonitorService
{
    // Energy estimate: 1 vCPU at 100% ≈ 0.0002 kWh per minute
    private const double KwhPerVCpuPerMinuteAt100Percent = 0.0002;

    public async Task<IReadOnlyList<ResourceMetric>> GetLatestMetricsAsync(CancellationToken ct = default)
    {
        try
        {
            var credential = new DefaultAzureCredential();
            var armClient = new ArmClient(credential);
            var metricsClient = new MetricsQueryClient(credential);

            var subscription = await armClient.GetDefaultSubscriptionAsync(ct);
            var vms = subscription.GetVirtualMachinesAsync(cancellationToken: ct);

            var metrics = new List<ResourceMetric>();
            await foreach (var vm in vms.WithCancellation(ct))
            {
                var metric = await QueryVmMetricsAsync(metricsClient, vm.Id!.ToString(), vm.Data.Name, vm.Data.Location.ToString(), ct);
                if (metric is not null)
                {
                    metrics.Add(metric);
                    db.ResourceMetrics.Add(metric);
                }
            }

            await db.SaveChangesAsync(ct);
            return metrics;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to query Azure metrics. Falling back to last known values.");
            return await db.ResourceMetrics
                .OrderByDescending(m => m.ObservedAt)
                .Take(20)
                .ToListAsync(ct);
        }
    }

    private static async Task<ResourceMetric?> QueryVmMetricsAsync(
        MetricsQueryClient client, string resourceId, string name, string region, CancellationToken ct)
    {
        var response = await client.QueryResourceAsync(
            resourceId,
            ["Percentage CPU", "Network In Total", "Network Out Total"],
            new MetricsQueryOptions
            {
                TimeRange = new QueryTimeRange(TimeSpan.FromMinutes(60)),
                Granularity = TimeSpan.FromMinutes(5)
            },
            ct);

        if (!response.HasValue) return null;

        var cpuMetric = response.Value.Metrics.FirstOrDefault(m => m.Name == "Percentage CPU");
        var netIn = response.Value.Metrics.FirstOrDefault(m => m.Name == "Network In Total");
        var netOut = response.Value.Metrics.FirstOrDefault(m => m.Name == "Network Out Total");

        double avgCpu = GetAverageValue(cpuMetric);
        double networkIn = GetAverageValue(netIn) / 1_000_000; // bytes → MB
        double networkOut = GetAverageValue(netOut) / 1_000_000;
        double energyKwh = avgCpu / 100.0 * KwhPerVCpuPerMinuteAt100Percent * 60; // 1h

        return new ResourceMetric
        {
            ResourceId = resourceId,
            ResourceName = name,
            ResourceType = "VirtualMachine",
            Region = region,
            CpuUtilizationPercent = Math.Round(avgCpu, 2),
            MemoryUtilizationPercent = 0, // Azure VM memory needs Diagnostics Agent
            NetworkInMbps = Math.Round(networkIn, 2),
            NetworkOutMbps = Math.Round(networkOut, 2),
            EnergyKwh = Math.Round(energyKwh, 6)
        };
    }

    private static double GetAverageValue(MetricResult? metric)
    {
        if (metric is null) return 0;
        var values = metric.TimeSeries
            .SelectMany(ts => ts.Values)
            .Where(v => v.Average.HasValue)
            .Select(v => v.Average!.Value);
        return values.Any() ? values.Average() : 0;
    }

    public async Task<ResourceMetric?> GetMetricByResourceIdAsync(string resourceId, CancellationToken ct = default)
        => await db.ResourceMetrics
            .Where(m => m.ResourceId == resourceId)
            .OrderByDescending(m => m.ObservedAt)
            .FirstOrDefaultAsync(ct);
}
