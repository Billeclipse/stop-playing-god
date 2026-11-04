using Godot;
using FileAccess = Godot.FileAccess;
using Spg.Core.Runs;

namespace StopPlayingGod;

/// <summary>
/// Saves each finished run's <see cref="RunSummary"/> as JSON under user://runs/ – the data a future
/// meta-progression (skill tree) will read. Local files only; nothing leaves the machine.
/// </summary>
public static class RunArchive
{
    public const string Folder = "user://runs";

    public static string? Save(RunSummary summary)
    {
        var dir = ProjectSettings.GlobalizePath(Folder);
        var error = DirAccess.MakeDirRecursiveAbsolute(dir);
        if (error != Error.Ok && error != Error.AlreadyExists)
        {
            GD.PushWarning($"Could not create {dir}: {error}");
            return null;
        }

        var stamp = Time.GetDatetimeStringFromSystem().Replace(":", "-");
        var path = $"{Folder}/run-{stamp}-seed{summary.Seed}.json";
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Write);
        if (file is null)
        {
            GD.PushWarning($"Could not write {path}: {FileAccess.GetOpenError()}");
            return null;
        }

        file.StoreString(summary.ToJson());
        return path;
    }
}
