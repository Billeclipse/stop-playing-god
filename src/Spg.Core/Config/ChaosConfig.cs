namespace Spg.Core.Config;

/// <summary>
/// How chaos is computed (crowding, hunger, recent law breaks, unhappiness) and what it unleashes.
/// Chaos drifts toward its target so it feels like a tide, not a flicker.
/// </summary>
public sealed record ChaosConfig
{
    public required double DriftPerHour { get; init; }

    /// <summary>
    /// Population at which crowding, hunger and unhappiness count fully toward chaos. Smaller towns count less
    /// (log scale): a hamlet's troubles stay small problems, a city's become disorder. Because population grows
    /// exponentially, this makes pressure rise steadily over time instead of spiking late.
    /// </summary>
    public required double SizeReferencePopulation { get; init; }

    /// <summary>Size factor for the smallest town (the First Two).</summary>
    public required double MinSizeFactor { get; init; }

    /// <summary>Chaos per unit of ln(people per house / comfortable).</summary>
    public required double CrowdingWeight { get; init; }

    /// <summary>Hunger at or above which a villager counts as hungry.</summary>
    public required double HungryLevel { get; init; }

    /// <summary>Chaos when every villager is hungry (scaled by the hungry share). Shortages show up, averages don't.</summary>
    public required double HungerWeight { get; init; }

    /// <summary>Chaos per √(recent law-break pressure).</summary>
    public required double LawBreakWeight { get; init; }

    public required double LawBreakDecayPerHour { get; init; }

    public required double HappinessComfort { get; init; }

    public required double UnhappinessWeight { get; init; }

    /// <summary>Ascending levels that fire <c>ChaosThresholdCrossed</c>.</summary>
    public required IReadOnlyList<double> Thresholds { get; init; }

    /// <summary>At this level the town is "lost" (the run continues; the Verdict notices).</summary>
    /// <summary>
    /// Lasting scars: each riot / fire / wave of defiance adds unrest that decays only slowly and adds to chaos.
    /// This is what makes the spiral inevitable – a town that has spiralled stays spiralled even when growth stops
    /// (e.g. at the population cap) and houses and food catch up.
    /// </summary>
    public required double UnrestPerRiot { get; init; }

    public required double UnrestPerFire { get; init; }

    public required double UnrestPerDefiance { get; init; }

    public required double UnrestDecayPerDay { get; init; }

    /// <summary>Chaos per point of unrest.</summary>
    public required double UnrestWeight { get; init; }

    /// <summary>
    /// Upper bound of unrest. Kept below <c>lostLevel − lostHysteresis</c> (validated) so scars alone can never keep
    /// a town lost: a god who cares for it (Bless/Inspire relieve unrest) can still bring it back.
    /// </summary>
    public required double UnrestMax { get; init; }

    public required double LostLevel { get; init; }

    /// <summary>A lost town counts as recovered only once chaos falls this far below <see cref="LostLevel"/>.</summary>
    public required double LostHysteresis { get; init; }

    public required RiotConfig Riot { get; init; }

    public required FireConfig Fire { get; init; }

    public required DefianceConfig Defiance { get; init; }
}
