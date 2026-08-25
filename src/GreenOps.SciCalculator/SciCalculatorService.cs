using GreenOps.Shared.Data;
using GreenOps.Shared.Interfaces;
using GreenOps.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GreenOps.SciCalculator;

/// <summary>
/// Implements the Green Software Foundation SCI formula:
/// SCI = (E × I + M) / R
/// where:
///   E = Energy consumed (kWh)
///   I = Grid carbon intensity (gCO₂eq/kWh)
///   M = Embodied carbon (gCO₂eq) amortized
///   R = Functional unit (API requests)
/// </summary>
public class SciCalculatorService(
    GreenOpsDbContext db,
    IResourceMonitorService resourceMonitor,
    ILogger<SciCalculatorService> logger) : ISciCalculatorService
{
    // Regional average carbon intensity (gCO₂eq/kWh) — sourced from electricityMaps 2024 data
    private static readonly Dictionary<string, double> RegionalCarbonIntensity = new(StringComparer.OrdinalIgnoreCase)
    {
        ["eastus"]          = 368.0,
        ["eastus2"]         = 368.0,
        ["westus"]          = 210.0,
        ["westus2"]         = 125.0, // Pacific Northwest, high hydro
        ["westeurope"]      = 295.0, // Netherlands
        ["northeurope"]     = 130.0, // Ireland + Nordics
        ["uksouth"]         = 233.0,
        ["ukwest"]          = 233.0,
        ["southeastasia"]   = 493.0, // Singapore
        ["eastasia"]        = 710.0, // Hong Kong
        ["australiaeast"]   = 680.0,
        ["centralindia"]    = 708.0,
        ["default"]         = 400.0, // global average
    };

    // Embodied carbon per VM hour by family (gCO₂eq) — Cloud Carbon Footprint coefficients
    private static readonly Dictionary<string, double> EmbodiedCarbonPerHour = new(StringComparer.OrdinalIgnoreCase)
    {
        ["VirtualMachine"] = 2.5,
        ["AppService"]     = 0.8,
        ["default"]        = 1.5,
    };

    public async Task<SciScore> CalculateAsync(string resourceId, CancellationToken ct = default)
    {
        var metric = await resourceMonitor.GetMetricByResourceIdAsync(resourceId, ct);
        if (metric is null)
        {
            logger.LogWarning("No metric found for resource {ResourceId}", resourceId);
            return new SciScore { ResourceId = resourceId };
        }

        return CalculateSci(metric);
    }

    public async Task<IReadOnlyList<SciScore>> GetSummaryAsync(CancellationToken ct = default)
    {
        var latestMetrics = await resourceMonitor.GetLatestMetricsAsync(ct);
        var scores = latestMetrics.Select(CalculateSci).ToList();

        // Persist the scores
        db.SciScores.AddRange(scores);
        await db.SaveChangesAsync(ct);

        return scores;
    }

    public async Task<IReadOnlyList<SciScore>> GetHistoryAsync(string resourceId, int limit = 24, CancellationToken ct = default)
        => await db.SciScores
            .Where(s => s.ResourceId == resourceId)
            .OrderByDescending(s => s.CalculatedAt)
            .Take(limit)
            .ToListAsync(ct);

    private SciScore CalculateSci(ResourceMetric metric)
    {
        // Look up carbon intensity for the region (fallback to default)
        var intensity = RegionalCarbonIntensity.TryGetValue(metric.Region, out var i) ? i
            : RegionalCarbonIntensity["default"];

        // Embodied carbon per observation hour
        var embodied = EmbodiedCarbonPerHour.TryGetValue(metric.ResourceType, out var m) ? m
            : EmbodiedCarbonPerHour["default"];

        // Estimate functional unit: requests/hour from CPU utilization proxy
        // A VM at 50% CPU ≈ 5,000 requests/hour (ballpark for web workloads)
        var functionalUnit = Math.Max(1, metric.CpuUtilizationPercent * 100);

        // SCI = (E × I + M) / R
        var operationalCarbon = metric.EnergyKwh * intensity; // gCO₂eq
        var totalCarbon = operationalCarbon + embodied;        // gCO₂eq
        var sci = totalCarbon / functionalUnit;                // gCO₂eq per request

        logger.LogDebug(
            "SCI for {Resource}: E={E}kWh × I={I} + M={M} / R={R} = {SCI:F4} gCO₂/req",
            metric.ResourceName, metric.EnergyKwh, intensity, embodied, functionalUnit, sci);

        return new SciScore
        {
            ResourceId = metric.ResourceId,
            ResourceName = metric.ResourceName,
            EnergyKwh = metric.EnergyKwh,
            CarbonIntensityGCo2PerKwh = intensity,
            EmbodiedCarbonGCo2 = embodied,
            FunctionalUnit = functionalUnit,
            SciValue = Math.Round(sci, 6),
            ObservationWindowMinutes = "60"
        };
    }
}
