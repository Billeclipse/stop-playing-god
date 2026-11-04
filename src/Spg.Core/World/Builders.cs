using Spg.Core.Config;

namespace Spg.Core.World;

/// <summary>
/// How many villagers build: enough for the housing shortage, but never more than a share of the workers. Lives in one
/// place so the rule (and its test) doesn't hide inside the decision system's activity scoring.
/// </summary>
public static class Builders
{
    /// <summary>
    /// <c>min(ceil(builderShare × workers), 1 + floor((shortage / houseCapacity) ^ builderGrowthExponent))</c>, at
    /// least 1 while anyone needs a home: a growing shortage calls more hands, while the share of workers keeps most
    /// of the town in the fields. With an exponent below 1 the hands grow slower than the shortage, so housing keeps
    /// falling behind an exponentially growing town (pillar 1) instead of settling at a fixed level of crowding.
    /// Zero when nobody needs housing.
    /// </summary>
    /// <param name="work">Work rules (builder share, house capacity).</param>
    /// <param name="workers">Villagers who could build (everyone but children).</param>
    /// <param name="shortage">People without a place: the morning's housing shortage plus the homeless.</param>
    public static int Count(WorkConfig work, int workers, int shortage)
    {
        if (shortage <= 0 || workers <= 0)
        {
            return 0;
        }

        var byShare = Math.Max(1, (int)Math.Ceiling(work.BuilderShare * workers));
        var missingHouses = shortage / (double)work.HouseCapacity;
        var byShortage = 1 + (int)Math.Floor(Math.Pow(missingHouses, work.BuilderGrowthExponent) + 1e-9);
        return Math.Min(byShare, byShortage);
    }
}
