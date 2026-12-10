using System.Globalization;
using System.Text;
using Spg.Core.Model;

namespace StopPlayingGod.Tests;

/// <summary>
/// What the trailer run will show and when (D96), worked out by <see cref="TrailerPlanner"/> before the first frame:
/// the scripted commands and, per beat, the Core ticks, villagers and tiles the camera has to be at. Ticks are the
/// tick Core shows once the step in question is done. Plain data; <see cref="Trailer"/> plays it.
/// </summary>
public sealed class TrailerPlan
{
    public long Seed { get; set; }

    /// <summary>Every scripted command, in tick order.</summary>
    public IReadOnlyList<TrailerCue> Cues { get; set; } = [];

    /// <summary>Beat 1: the first two people, from this morning hour of day one.</summary>
    public long FirstMorning { get; set; }

    /// <summary>Beat 2: one year of seasons at Fastest, from here …</summary>
    public long SeasonsFrom { get; set; }

    /// <summary>… to here, then a year per step (always the same hour of the year) up to <see cref="GrowthTo"/>.</summary>
    public long SeasonsTo { get; set; }

    public long GrowthTo { get; set; }

    /// <summary>Beat 3: the decree and the first law-breaker out of doors by day.</summary>
    public long DecreeTick { get; set; }

    public LawId Law { get; set; }

    public long BreakTick { get; set; }

    public int Breaker { get; set; }

    /// <summary>Beat 4: the card shots – a prayer granted, a trial pardoned, strangers welcomed.</summary>
    public IReadOnlyList<TrailerCardShot> CardShots { get; set; } = [];

    /// <summary>Beat 5: bless the plaza, inspire, smite.</summary>
    public long BlessTick { get; set; }

    public long InspireTick { get; set; }

    public TilePos InspireTile { get; set; }

    public long SmiteTick { get; set; }

    public int SmiteTarget { get; set; }

    /// <summary>Beat 6: a crowded, hungry morning after a riot (anger still on).</summary>
    public long CrowdTick { get; set; }

    /// <summary>Beat 7: a house that burns at midnight, and its plot.</summary>
    public long FireTick { get; set; }

    public TilePos FireTile { get; set; }

    /// <summary>Beat 8: a riot and the step Core calls the town lost (the riot may come just before or just after).</summary>
    public long RiotTick { get; set; }

    public long LostTick { get; set; }

    /// <summary>Beat 9: THE RESET.</summary>
    public long ResetTick { get; set; }

    /// <summary>The plan as the lines the tool prints (and D96 quotes).</summary>
    public string Describe(Spg.Core.Time.GameClock clock)
    {
        string At(long tick) => string.Create(CultureInfo.InvariantCulture, $"tick {tick} (year {clock.YearAt(tick)}, {clock.HourOfDay(tick):00}:00)");
        var text = new StringBuilder();
        text.AppendLine(CultureInfo.InvariantCulture, $"Trailer plan for seed {Seed}:");
        text.AppendLine(CultureInfo.InvariantCulture, $"  1 first two      from {At(FirstMorning)}");
        text.AppendLine(CultureInfo.InvariantCulture, $"  2 growth         seasons {At(SeasonsFrom)} → {At(SeasonsTo)}, a year per step to {At(GrowthTo)}");
        text.AppendLine(CultureInfo.InvariantCulture, $"  3 law            {Law} decreed at {At(DecreeTick)}, villager {Breaker} breaks it at {At(BreakTick)}");
        foreach (var shot in CardShots)
        {
            text.AppendLine(CultureInfo.InvariantCulture, $"  4 cards          shot at {At(shot.Start)}, subject {shot.Subject?.ToString(CultureInfo.InvariantCulture) ?? "plaza"}, answers at {string.Join(", ", shot.Answers)}");
        }

        text.AppendLine(CultureInfo.InvariantCulture, $"  5 powers         bless {At(BlessTick)}, inspire {InspireTile} at {InspireTick}, smite villager {SmiteTarget} at {SmiteTick}");
        text.AppendLine(CultureInfo.InvariantCulture, $"  6 crowding       {At(CrowdTick)}");
        text.AppendLine(CultureInfo.InvariantCulture, $"  7 night fire     plot {FireTile} burns at {At(FireTick)}");
        text.AppendLine(CultureInfo.InvariantCulture, $"  8 riot and lost  riot {At(RiotTick)}, lost {At(LostTick)}");
        text.AppendLine(CultureInfo.InvariantCulture, $"  9 reset          {At(ResetTick)}");
        foreach (var cue in Cues)
        {
            text.AppendLine(CultureInfo.InvariantCulture, $"  cue {At(cue.Tick)}: {cue.Note}");
        }

        return text.ToString();
    }
}
