using Godot;

namespace StopPlayingGod;

/// <summary>
/// Tiny local UI memory in user://ui.cfg (no network, no telemetry): has the player seen the legend before (it starts
/// expanded on the very first run, collapsed afterwards)? The <c>[playtest] log</c> key that v0.2-preview wrote here is
/// no longer read: only <c>--playtest-log</c> turns the playtest log on (B03, D102).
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
}
