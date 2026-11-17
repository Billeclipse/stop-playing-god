namespace Spg.Core.Config;

/// <summary>
/// Everything the town asks of its god and waits for (docs/design-v0.2.md), loaded from <c>demands.json</c>: how
/// many demands may be open at once and the settings of each kind. Kept out of balance.json, which is long enough.
/// </summary>
public sealed record DemandsConfig
{
    /// <summary>The most demands open at once; one that comes due while this many are open waits.</summary>
    public required int MaxOpen { get; init; }

    /// <summary>Prayers – v0.1's petitions, the first kind of demand.</summary>
    public required PetitionsConfig Prayer { get; init; }
}
