namespace Spg.Core.Config;

/// <summary>Life-stage boundaries, as ages in years, and how fast childhood passes.</summary>
public sealed record AgingConfig
{
    /// <summary>Calendar years from birth to <see cref="AdultAgeYears"/>; after that one year is one year (D133).</summary>
    public required double ChildhoodCalendarYears { get; init; }

    /// <summary>Coming of age: work as an adult, a partner, children, trials. Never under 18 (validated).</summary>
    public required double AdultAgeYears { get; init; }

    public required double ElderAgeYears { get; init; }
}
