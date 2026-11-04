using Godot;

namespace StopPlayingGod;

/// <summary>
/// Tiny local UI memory in user://ui.cfg (no network, no telemetry). Today only: has the player seen the legend
/// before? The legend starts expanded on the very first run, collapsed afterwards; within a session it keeps
/// whatever state the player left it in.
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
