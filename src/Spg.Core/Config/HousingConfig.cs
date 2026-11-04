namespace Spg.Core.Config;

/// <summary>Pairing (couples) and family moves.</summary>
public sealed record HousingConfig
{
    public required double PairingChancePerDay { get; init; }

    public required double PairingMaxAgeYears { get; init; }

    /// <summary>Villagers this old (or partnered) can move house on their own; younger ones move with a parent.</summary>
    public required double MoveOutAloneAgeYears { get; init; }

}
