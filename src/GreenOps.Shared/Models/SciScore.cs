namespace GreenOps.Shared.Models;

/// <summary>
/// Software Carbon Intensity score per the Green Software Foundation specification.
/// SCI = (E × I + M) / R
/// </summary>
public class SciScore
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string ResourceId { get; set; } = string.Empty;
    public string ResourceName { get; set; } = string.Empty;

    /// <summary>Energy consumed (kWh) over the observation window.</summary>
    public double EnergyKwh { get; set; }

    /// <summary>Carbon intensity of the grid (gCO₂eq/kWh) for the resource's region.</summary>
    public double CarbonIntensityGCo2PerKwh { get; set; }

    /// <summary>Embodied carbon (gCO₂eq) amortized over the hardware lifecycle.</summary>
    public double EmbodiedCarbonGCo2 { get; set; }

    /// <summary>Functional unit — number of API requests served in the observation window.</summary>
    public double FunctionalUnit { get; set; }

    /// <summary>Final SCI value: gCO₂eq per API request.</summary>
    public double SciValue { get; set; }

    public string SciRating => SciValue switch
    {
        < 0.1 => "A+",
        < 0.5 => "A",
        < 1.0 => "B",
        < 5.0 => "C",
        _ => "D"
    };

    public DateTimeOffset CalculatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string ObservationWindowMinutes { get; set; } = "60";
}
