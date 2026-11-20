using Godot;

namespace StopPlayingGod;

/// <summary>
/// Tiny local UI memory in user://ui.cfg (no network, no telemetry): has the player seen the legend before (it starts
/// expanded on the very first run, collapsed afterwards), and is the local playtest log on (D88)?
/// </summary>
public static class UiSettings
{
    private const string FilePath = "user://ui.cfg";

    /// <summary>True on the first run ever (and records that the legend has now been seen).</summary>
    public static bool LegendStartsExpanded()
    {
        using var file = new ConfigFile();
        var seen = file.Load(FilePath) == Error.Ok && file.GetValue("legend", "seen", false).AsBool();
        if (!seen)
        {
            file.SetValue("legend", "seen", true);
            file.Save(FilePath);
        }

        return !seen;
    }

    /// <summary>
    /// Whether the local playtest log records (<c>[playtest] log</c> in ui.cfg; on by default on the v0.2 playtest
    /// branch). The key is written on first use, so the switch is there to find and edit.
    /// </summary>
    public static bool PlaytestLogOn()
    {
        using var file = new ConfigFile();
        var loaded = file.Load(FilePath) == Error.Ok;
        if (!loaded || !file.HasSectionKey("playtest", "log"))
        {
            file.SetValue("playtest", "log", true);
            file.Save(FilePath);
            return true;
        }

        return file.GetValue("playtest", "log", true).AsBool();
    }
}
