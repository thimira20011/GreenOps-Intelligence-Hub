namespace GreenOps.Shared.Models;

/// <summary>
/// Snapshot of a cloud resource's utilization at a point in time.
/// </summary>
public class ResourceMetric
{
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>Azure resource ID or a demo resource identifier.</summary>
    public string ResourceId { get; set; } = string.Empty;

    public string ResourceName { get; set; } = string.Empty;
    public string ResourceType { get; set; } = string.Empty; // e.g. "VirtualMachine", "AppService"
    public string Region { get; set; } = string.Empty;

    public double CpuUtilizationPercent { get; set; }
    public double MemoryUtilizationPercent { get; set; }
    public double NetworkInMbps { get; set; }
    public double NetworkOutMbps { get; set; }

    /// <summary>Estimated energy consumed during this observation window (kWh).</summary>
    public double EnergyKwh { get; set; }

    public DateTimeOffset ObservedAt { get; set; } = DateTimeOffset.UtcNow;
}
