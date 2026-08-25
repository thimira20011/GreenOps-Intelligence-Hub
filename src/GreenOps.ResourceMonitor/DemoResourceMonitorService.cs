using GreenOps.Shared.Data;
using GreenOps.Shared.Interfaces;
using GreenOps.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GreenOps.ResourceMonitor;

/// <summary>
/// Demo-mode resource monitor that generates realistic synthetic metrics.
/// Activated when GREENOPS_MODE=demo — no Azure subscription required.
/// </summary>
public class DemoResourceMonitorService(
    GreenOpsDbContext db,
    ILogger<DemoResourceMonitorService> logger) : IResourceMonitorService
{
    private static readonly string[] Regions = ["eastus", "westeurope", "southeastasia", "uksouth"];

    private static readonly (string Id, string Name, string Type)[] DemoResources =
    [
        ("demo-vm-001", "web-frontend-vm", "VirtualMachine"),
        ("demo-vm-002", "api-backend-vm", "VirtualMachine"),
        ("demo-vm-003", "worker-processor-vm", "VirtualMachine"),
        ("demo-app-001", "greenops-api-app", "AppService"),
        ("demo-app-002", "greenops-worker-app", "AppService"),
    ];

    public async Task<IReadOnlyList<ResourceMetric>> GetLatestMetricsAsync(CancellationToken ct = default)
    {
        logger.LogDebug("Generating demo resource metrics");

        var rng = new Random();
        var metrics = DemoResources.Select((r, i) =>
        {
            // Simulate realistic utilization curves with some noise
            double baseCpu = r.Type == "VirtualMachine" ? 35 + i * 8 : 20 + i * 5;
            double cpu = Math.Clamp(baseCpu + (rng.NextDouble() - 0.5) * 20, 5, 95);
            double mem = Math.Clamp(45 + i * 10 + (rng.NextDouble() - 0.5) * 15, 20, 90);
            double netIn = Math.Round(rng.NextDouble() * 50 + 5, 2);
            double netOut = Math.Round(rng.NextDouble() * 20 + 2, 2);
            double energyKwh = Math.Round(cpu / 100.0 * 0.012, 6); // Simplified model

            return new ResourceMetric
            {
                ResourceId = r.Id,
                ResourceName = r.Name,
                ResourceType = r.Type,
                Region = Regions[i % Regions.Length],
                CpuUtilizationPercent = Math.Round(cpu, 2),
                MemoryUtilizationPercent = Math.Round(mem, 2),
                NetworkInMbps = netIn,
                NetworkOutMbps = netOut,
                EnergyKwh = energyKwh,
                ObservedAt = DateTimeOffset.UtcNow
            };
        }).ToList();

        db.ResourceMetrics.AddRange(metrics);
        await db.SaveChangesAsync(ct);

        return metrics;
    }

    public async Task<ResourceMetric?> GetMetricByResourceIdAsync(string resourceId, CancellationToken ct = default)
        => await db.ResourceMetrics
            .Where(m => m.ResourceId == resourceId)
            .OrderByDescending(m => m.ObservedAt)
            .FirstOrDefaultAsync(ct);
}
