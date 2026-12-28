using Godot;
using FileAccess = Godot.FileAccess;
using Spg.Core.Runs;

namespace StopPlayingGod;

/// <summary>
/// Saves each finished run's <see cref="RunSummary"/> as JSON under user://runs/ – the data a future
/// meta-progression (skill tree) will read. Local files only; nothing leaves the machine. Test runs pass another
/// folder or none (<see cref="Main.ArchiveFolder"/>, <c>--no-archive</c> / <c>--archive-dir</c>, D94), so they never
/// mix with the player's runs.
/// </summary>
public static class RunArchive
{
    /// <summary>Where normal play keeps its runs.</summary>
    public const string Folder = "user://runs";

    /// <summary>Command-line switch: do not save run summaries at all.</summary>
    public const string NoArchiveArgument = "--no-archive";

    /// <summary>Command-line option: save run summaries into this folder instead.</summary>
    public const string ArchiveDirArgument = "--archive-dir";

    /// <summary>
    /// The folder the command line asks for: null for <c>--no-archive</c>, the path after <c>--archive-dir</c>, else
    /// <paramref name="fallback"/>.
    /// </summary>
    public static string? FolderFromCommandLine(string? fallback)
    {
        var args = OS.GetCmdlineArgs().Concat(OS.GetCmdlineUserArgs()).ToArray(); // with or without "--", like --no-playtest-log
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == NoArchiveArgument)
            {
                return null;
            }

            if (args[i] == ArchiveDirArgument && i + 1 < args.Length)
            {
                return args[i + 1];
            }
        }

        return fallback;
    }

    /// <summary>Lists the run files in <paramref name="folder"/> (empty if it does not exist).</summary>
    public static string[] Files(string folder) =>
        DirAccess.DirExistsAbsolute(ProjectSettings.GlobalizePath(folder)) ? DirAccess.GetFilesAt(folder) : [];

    /// <summary>Writes one run into <paramref name="folder"/>. Returns its path, or null (with a warning) if that failed; no half-written file stays.</summary>
    public static string? Save(RunSummary summary, string folder)
    {
        var dir = ProjectSettings.GlobalizePath(folder);
        var error = DirAccess.MakeDirRecursiveAbsolute(dir);
        if (error != Error.Ok && error != Error.AlreadyExists)
        {
            GD.PushWarning($"Could not create {dir}: {error}");
            return null;
        }

        var stamp = Time.GetDatetimeStringFromSystem().Replace(":", "-");
        var path = $"{folder.TrimEnd('/', '\\')}/run-{stamp}-seed{summary.Seed}.json";
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Write);
        if (file is null)
        {
            GD.PushWarning($"Could not write {path}: {FileAccess.GetOpenError()}");
            return null;
        }

        if (!file.StoreString(summary.ToJson()))
        {
            GD.PushWarning($"Could not write {path}: {file.GetError()}");
            file.Close(); // or Windows won't delete it
            DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(path));
            return null;
        }

        return path;
    }
}
