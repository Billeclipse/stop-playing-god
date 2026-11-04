namespace Spg.Core.Config;

/// <summary>Pairing (couples) and family moves.</summary>
public sealed record HousingConfig
{
    public required double PairingChancePerDay { get; init; }

    public required double PairingMaxAgeYears { get; init; }

}
