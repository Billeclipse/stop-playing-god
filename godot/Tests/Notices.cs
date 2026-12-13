using System.Text;
using Godot;

namespace StopPlayingGod.Tests;

/// <summary>
/// Release tool (tools/release.sh, D106): writes the Godot Engine's own licence and its third-party copyright notices,
/// as compiled into this very engine binary, so the release zips carry the notices of the exact engine they ship
/// (Godot's MIT licence asks for its copyright and licence text to ship with the game; QA B09). Usage:
/// <c>godot --headless --path godot res://Tests/Notices.tscn -- --out &lt;dir&gt;</c> → GODOT-LICENSE.txt and
/// GODOT-COPYRIGHT.txt, and prints "Godot version: …" for the caller to check.
/// </summary>
public sealed partial class Notices : Node
{
    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        var at = System.Array.IndexOf(args, "--out");
        if (at < 0 || at + 1 >= args.Length)
        {
            GD.PrintErr("Notices: pass -- --out <dir>");
            GetTree().Quit(2);
            return;
        }

        var dir = args[at + 1];
        var version = (string)Engine.GetVersionInfo()["string"];
        System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "GODOT-LICENSE.txt"), Engine.GetLicenseText());
        System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "GODOT-COPYRIGHT.txt"), Copyright(version));
        GD.Print($"Godot version: {version}");
        GetTree().Quit(0);
    }

    /// <summary>The engine's copyright info (every component and its files) and the full text of every licence named.</summary>
    private static string Copyright(string version)
    {
        var text = new StringBuilder();
        text.Append("Godot Engine ").Append(version).AppendLine(" – copyright and third-party notices");
        text.AppendLine("(as compiled into the engine: Engine.get_copyright_info() and Engine.get_license_info())");
        foreach (var component in Engine.GetCopyrightInfo())
        {
            text.AppendLine().Append("Component: ").AppendLine((string)component["name"]);
            foreach (var part in (Godot.Collections.Array)component["parts"])
            {
                var p = (Godot.Collections.Dictionary)part;
                text.Append(" Files: ").AppendLine(string.Join(", ", (string[])p["files"]));
                foreach (var line in (string[])p["copyright"])
                {
                    text.Append(" Copyright: ").AppendLine(line);
                }

                text.Append(" License: ").AppendLine((string)p["license"]);
            }
        }

        foreach (var (name, body) in Engine.GetLicenseInfo())
        {
            text.AppendLine().Append("License: ").AppendLine((string)name);
            foreach (var line in ((string)body).Split('\n'))
            {
                text.Append(' ').AppendLine(line.Length == 0 ? "." : line);
            }
        }

        return text.ToString();
    }
}
