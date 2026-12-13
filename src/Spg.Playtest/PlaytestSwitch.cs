namespace Spg.Playtest;

/// <summary>
/// Whether a launch records a playtest log. The log is a private instrument for playtests (D88), so it is **off**
/// unless the launch passes <see cref="OnArgument"/>; <see cref="OffArgument"/> still works and wins over it. Nothing
/// else turns it on: the v0.2-preview build wrote <c>[playtest] log=true</c> into every player's <c>ui.cfg</c>, so that
/// key is no longer read (QA B03, D102). Pure, so the rule is unit-tested; the Godot host passes its command line in.
/// </summary>
public static class PlaytestSwitch
{
    /// <summary>Turns the playtest log on for this launch (among Godot's own arguments or after "--").</summary>
    public const string OnArgument = "--playtest-log";

    /// <summary>Keeps the log off even if <see cref="OnArgument"/> is passed too.</summary>
    public const string OffArgument = "--no-playtest-log";

    /// <summary>True when <paramref name="arguments"/> ask for the log and don't also refuse it.</summary>
    public static bool IsOn(IReadOnlyCollection<string> arguments) =>
        arguments.Contains(OnArgument, StringComparer.Ordinal) && !arguments.Contains(OffArgument, StringComparer.Ordinal);
}
