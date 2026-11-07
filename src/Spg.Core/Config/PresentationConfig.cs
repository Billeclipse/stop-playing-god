namespace Spg.Core.Config;

/// <summary>
/// Player-facing pacing knobs read by the presentation (Core's rules ignore them): the selectable speeds and their
/// names, and how much time slows while the cursor is on a villager. They live with the balance data because
/// they change how a session *feels* and are tuned together with <see cref="TargetsConfig.TicksPerSecondAt1x"/>.
/// </summary>
public sealed record PresentationConfig
{
    /// <summary>Selectable speed multipliers, slowest first (pause is always available on top).</summary>
    public required IReadOnlyList<double> Speeds { get; init; }

    /// <summary>One display name per entry in <see cref="Speeds"/>, e.g. "Slow", "Normal".</summary>
    public required IReadOnlyList<string> SpeedNames { get; init; }

    /// <summary>Index into <see cref="Speeds"/> of the speed a new session starts at.</summary>
    public required int DefaultSpeedIndex { get; init; }

    /// <summary>Names of the seasons shown in the HUD, one per <see cref="TimeConfig.SeasonsPerYear"/>.</summary>
    public required IReadOnlyList<string> SeasonNames { get; init; }

    /// <summary>Speed multiplier applied while the cursor is on a villager (so they can be clicked).</summary>
    public required double HoverSpeed { get; init; }

    /// <summary>Villager board: happiness at or above this counts as "happy".</summary>
    public required double BoardHappyAtLeast { get; init; }

    /// <summary>Villager board: happiness below this counts as "unhappy" (in between is "OK").</summary>
    public required double BoardUnhappyBelow { get; init; }
}
