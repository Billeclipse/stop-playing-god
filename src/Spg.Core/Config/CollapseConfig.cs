namespace Spg.Core.Config;

/// <summary>
/// What a lost town does to itself. Once chaos has reached the lost level nobody is born and nobody arrives, chaos
/// stays there, and riots and fires grow deadlier by the day – so a town the god will not end ends by itself, within
/// a couple of minutes, instead of sitting at the population cap forever.
/// </summary>
public sealed record CollapseConfig
{
    /// <summary>
    /// Every day since the town was lost multiplies the death chance of riots and fires by this (capped at 1):
    /// at 1.12 a riot's 1 % becomes certain death for every grown-up after about 41 days.
    /// </summary>
    public required double DeathGrowthPerDay { get; init; }
}
