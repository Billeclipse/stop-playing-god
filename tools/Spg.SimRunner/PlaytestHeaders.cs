using System.Reflection;
using Spg.Core;
using Spg.Core.Config;
using Spg.Playtest;

namespace Spg.SimRunner;

/// <summary>
/// The header of a playtest log as SimRunner sees it: the build, the config hashes and the speeds of the config in use.
/// The game builds its own header the same way (godot/Scripts/PlaytestTap.cs); both hash the same embedded files, so a
/// log written by the game and the model run here can be told to be on the same tuning.
/// </summary>
public static class PlaytestHeaders
{
    /// <summary>Core's version plus the commit it was built from, e.g. "0.1.0+1bdb65c".</summary>
    public static string Build() =>
        PlaytestFiles.BuildName(CoreInfo.Version, typeof(Simulation).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);

    /// <summary>Short hashes of the four embedded config files (balance, demands, names, verdict).</summary>
    public static Dictionary<string, string> EmbeddedConfigHashes(string? balanceJson = null) => new()
    {
        ["balance.json"] = PlaytestFiles.ShortHash(balanceJson ?? ConfigLoader.ReadResource(ConfigLoader.BalanceResource)),
        ["demands.json"] = PlaytestFiles.ShortHash(ConfigLoader.ReadResource(ConfigLoader.DemandsResource)),
        ["names.json"] = PlaytestFiles.ShortHash(ConfigLoader.ReadResource(ConfigLoader.NamesResource)),
        ["verdict.json"] = PlaytestFiles.ShortHash(ConfigLoader.ReadResource(ConfigLoader.VerdictResource)),
    };

    /// <summary>A header for a run of <paramref name="config"/> on <paramref name="seed"/> starting at <paramref name="speed"/>.</summary>
    public static PlaytestHeader For(GameConfig config, long ticksPerYear, long seed, double speed, string startedLocal, Dictionary<string, string> hashes) => new()
    {
        Build = Build(),
        Seed = seed,
        StartSpeed = speed,
        WindowWidth = 0,
        WindowHeight = 0,
        StartedLocal = startedLocal,
        ConfigHashes = hashes,
        TicksPerSecondAt1x = config.Targets.TicksPerSecondAt1x,
        TicksPerYear = ticksPerYear,
        Speeds = config.Presentation.Speeds.ToList(),
        SpeedNames = config.Presentation.SpeedNames.ToList(),
    };
}
