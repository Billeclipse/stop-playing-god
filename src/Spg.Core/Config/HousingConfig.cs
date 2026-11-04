namespace Spg.Core.Config;

/// <summary>Pairing (couples) and family moves.</summary>
public sealed record HousingConfig
{
    public required double PairingChancePerDay { get; init; }

    public required double PairingMaxAgeYears { get; init; }

    /// <summary>How many single adults one villager considers per day (keeps pairing O(n)).</summary>
    public required int PairingCandidates { get; init; }
}
