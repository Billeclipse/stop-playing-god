namespace Spg.Core.Config;

/// <summary>Life-stage boundaries in in-game years.</summary>
public sealed record AgingConfig
{
    public required double AdultAgeYears { get; init; }

    public required double ElderAgeYears { get; init; }
}
