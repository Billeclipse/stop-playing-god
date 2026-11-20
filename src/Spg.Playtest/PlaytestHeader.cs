namespace Spg.Playtest;

/// <summary>
/// What a playtest log is about: which build and tuning, which seed, at what speed and window, and when. The config
/// hashes let two runs on different tuning be told apart; the speeds and tick rate let the analyzer name speeds and
/// re-run the pressure model for the same seed.
/// </summary>
public sealed record PlaytestHeader
{
    /// <summary>Core version plus the git commit it was built from (e.g. "0.1.0+1bdb65c").</summary>
    public required string Build { get; init; }

    public required long Seed { get; init; }

    /// <summary>The speed multiplier the run started at (0 = paused).</summary>
    public required double StartSpeed { get; init; }

    public required int WindowWidth { get; init; }

    public required int WindowHeight { get; init; }

    /// <summary>The host's local date and time when the run started, "yyyy-MM-ddTHH:mm:ss".</summary>
    public required string StartedLocal { get; init; }

    /// <summary>Short SHA-256 of each config file ("balance.json" → "3f2a…"), see <see cref="PlaytestFiles.ShortHash"/>.</summary>
    public required Dictionary<string, string> ConfigHashes { get; init; }

    /// <summary>Simulation ticks per real second at 1× (each tick is one in-game hour).</summary>
    public required double TicksPerSecondAt1x { get; init; }

    public required long TicksPerYear { get; init; }

    /// <summary>The selectable speeds and their names ("Slow", "Normal", …), in the same order.</summary>
    public required List<double> Speeds { get; init; }

    public required List<string> SpeedNames { get; init; }

    /// <summary>The name of a speed multiplier ("Normal"), "Paused" for 0, or "1.5×" when it is not one of the speeds.</summary>
    public string SpeedName(double speed)
    {
        if (speed <= 0)
        {
            return "Paused";
        }

        for (var i = 0; i < Speeds.Count && i < SpeedNames.Count; i++)
        {
            if (Math.Abs(Speeds[i] - speed) < 1e-9)
            {
                return SpeedNames[i];
            }
        }

        return FormattableString.Invariant($"{speed:0.##}×");
    }
}
