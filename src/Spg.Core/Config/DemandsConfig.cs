namespace Spg.Core.Config;

/// <summary>
/// Everything the town asks of its god and waits for (docs/design-v0.2.md), loaded from <c>demands.json</c>: the one
/// cadence all kinds share, how many demands may be open at once, and the settings of each kind. Kept out of
/// balance.json, which is long enough.
/// </summary>
public sealed record DemandsConfig
{
    /// <summary>The most demands open at once; one that comes due while this many are open waits.</summary>
    public required int MaxOpen { get; init; }

    /// <summary>No demands before this many years.</summary>
    public required double FirstAfterYears { get; init; }

    /// <summary>No demands while the town is smaller than this.</summary>
    public required int MinPopulation { get; init; }

    /// <summary>Years between demands at <see cref="RampMinPopulation"/> people or fewer.</summary>
    public required double IntervalYearsAtMin { get; init; }

    /// <summary>Years between demands at <see cref="RampMaxPopulation"/> people or more – the god is always slightly losing.</summary>
    public required double IntervalYearsAtMax { get; init; }

    public required int RampMinPopulation { get; init; }

    public required int RampMaxPopulation { get; init; }

    /// <summary>Each interval is the ramp's value × (1 ± this).</summary>
    public required double IntervalJitter { get; init; }

    /// <summary>When nobody has anything to ask, look again after this many days.</summary>
    public required double RetryDays { get; init; }

    /// <summary>A demand that came due while every slot was taken waits at most this long, then is let go.</summary>
    public required double QueueYears { get; init; }

    /// <summary>Feed words put before what the town did when nobody answered (e.g. "No answer came.").</summary>
    public required string SilentText { get; init; }

    /// <summary>Prayers – v0.1's petitions.</summary>
    public required PetitionsConfig Prayer { get; init; }

    /// <summary>A villager brought before the god for breaking a law again.</summary>
    public required TrialConfig Trial { get; init; }

    /// <summary>Strangers at the gate who ask to settle.</summary>
    public required StrangersConfig Strangers { get; init; }

    /// <summary>A faithful thief who confesses.</summary>
    public required ConfessionConfig Confession { get; init; }

    /// <summary>Two families with crossed grudges.</summary>
    public required FeudConfig Feud { get; init; }

    /// <summary>A ringleader who stirs their friends.</summary>
    public required RingleaderCardConfig Ringleader { get; init; }

    /// <summary>What the town's prophet says the god forbids or allows.</summary>
    public required ProphetCardConfig Prophet { get; init; }

    /// <summary>
    /// Years until the next demand in a town of <paramref name="population"/>, before jitter: shrinks on a log scale
    /// from <see cref="IntervalYearsAtMin"/> to <see cref="IntervalYearsAtMax"/> as the town grows.
    /// </summary>
    public double IntervalYears(int population)
    {
        var low = Math.Max(1, RampMinPopulation);
        var high = Math.Max(low + 1, RampMaxPopulation);
        var t = Math.Clamp(Math.Log(Math.Max(population, 1) / (double)low) / Math.Log(high / (double)low), 0, 1);
        return IntervalYearsAtMin + ((IntervalYearsAtMax - IntervalYearsAtMin) * t);
    }
}
