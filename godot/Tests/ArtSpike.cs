using Godot;
using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Model;
using StopPlayingGod.Tests.Spike;

namespace StopPlayingGod.Tests;

/// <summary>
/// Developer tool for v0.3 G0 (needs a real display, not --headless; not part of verify.sh): runs a real Core
/// simulation (seed 42, shipped config, no player commands) until it has about 50 and then about 400 people, and
/// renders that state – read-only – with the candidate CC0 packs and with today's procedural art, at the game's map
/// size, into docs/screenshots/v0.3-spike. No rules here: it only ticks Core and reads State / Layout / events.
/// Usage: godot --path godot res://Tests/ArtSpike.tscn [-- --out &lt;dir&gt;] [--only &lt;text in file name&gt;]
/// </summary>
public sealed partial class ArtSpike : Node
{
    private const long Seed = 42;
    private const int SettleFrames = 4;

    private static readonly SpikeShot[] Shots =
    [
        new("tiny-1280x720-a-50-fit.png", "tiny", 50, 720, 0, 0),
        new("tiny-1280x720-b-50-int2.png", "tiny", 50, 720, 2, 0),
        new("tiny-1920x1080-a-50-fit.png", "tiny", 50, 1080, 0, 0),
        new("tiny-1920x1080-b-50-int2.png", "tiny", 50, 1080, 2, 0),
        new("ninja-1280x720-a-50-fit.png", "ninja", 50, 720, 0, 0),
        new("procedural-1280x720-50-fit.png", "procedural", 50, 720, 0, 0),
        new("tiny-1280x720-c-400-fit-nocap.png", "tiny", 400, 720, 0, 0),
        new("tiny-1280x720-d-400-fit-cap6.png", "tiny", 400, 720, 0, 6),
        new("tiny-1280x720-e-400-int2-cap6.png", "tiny", 400, 720, 2, 6),
        new("tiny-1920x1080-c-400-fit-nocap.png", "tiny", 400, 1080, 0, 0),
        new("tiny-1920x1080-d-400-fit-cap6.png", "tiny", 400, 1080, 0, 6),
        new("tiny-1920x1080-e-400-int2-cap6.png", "tiny", 400, 1080, 2, 6),
        new("tiny-1920x1080-f-400-int3-cap6.png", "tiny", 400, 1080, 3, 6),
        new("ninja-1280x720-d-400-fit-cap6.png", "ninja", 400, 720, 0, 6),
        new("procedural-1280x720-400-fit.png", "procedural", 400, 720, 0, 0),
    ];

    private readonly List<(TilePos Tile, long Tick)> _fires = new();
    private string _outDir = string.Empty;
    private string? _only;

    public override async void _Ready()
    {
        try
        {
            ParseArgs();
            DirAccess.MakeDirRecursiveAbsolute(_outDir);
            var font = GD.Load<FontFile>("res://assets/kenney-fonts/kenpixel.ttf");
            font.Antialiasing = TextServer.FontAntialiasing.None;
            font.SubpixelPositioning = TextServer.SubpixelPositioning.Disabled;
            var packs = new Dictionary<string, SpikePack?> { ["tiny"] = new TinyPack(), ["ninja"] = new NinjaPack(), ["procedural"] = null };

            using var session = new GameSession(ConfigLoader.LoadDefault(), Seed);
            session.On<HouseBurned>(e => _fires.Add((e.Tile, e.Tick)));
            foreach (var (people, season) in new[] { (50, 0), (400, 2) })
            {
                AdvanceTo(session, people, season);
                foreach (var shot in Shots.Where(s => s.People == people && (_only is null || s.File.Contains(_only, StringComparison.Ordinal))))
                {
                    await Render(shot, packs[shot.Pack], session);
                }
            }

            GD.Print("ART SPIKE DONE");
            GetTree().Quit(0);
        }
        catch (Exception ex)
        {
            GD.PushError($"Art spike failed: {ex}");
            GetTree().Quit(1);
        }
    }

    private void ParseArgs()
    {
        _outDir = ProjectSettings.GlobalizePath("res://").TrimEnd('/') + "/../docs/screenshots/v0.3-spike";
        var args = OS.GetCmdlineUserArgs();
        for (var i = 0; i < args.Length - 1; i++)
        {
            switch (args[i])
            {
                case "--out": _outDir = args[++i]; break;
                case "--only": _only = args[++i]; break;
            }
        }
    }

    /// <summary>
    /// Ticks Core (no commands) until it has at least <paramref name="people"/> villagers, in daytime (10:00–15:00, so
    /// most are outdoors) and in season <paramref name="season"/> (0 spring … 3 winter), so the crops differ per shot.
    /// </summary>
    private void AdvanceTo(GameSession session, int people, int season)
    {
        var sim = session.Simulation;
        var limit = sim.State.Tick + (sim.Clock.TicksPerYear * 120);
        bool Ready() => sim.State.Population >= people && sim.Clock.HourOfDay(sim.State.Tick) is >= 10 and <= 15 &&
                        sim.Clock.SeasonIndex(sim.State.Tick) == season;
        while (!Ready() && sim.State.Tick < limit && !sim.State.RunEnded)
        {
            sim.Tick();
        }

        var max = sim.State.Villagers.GroupBy(v => v.Tile).Max(g => g.Count());
        var outdoors = sim.State.Villagers.Where(v => v.Activity is not (Activity.Sleep or Activity.Reproduce)).GroupBy(v => v.Tile).ToList();
        var fieldMax = outdoors.Where(g => sim.Layout.IsField(g.Key)).Select(g => g.Count()).DefaultIfEmpty(0).Max();
        var over = outdoors.Where(g => g.Count() > 6).Select(g => $"({g.Key.X},{g.Key.Y})={g.Count()}");
        GD.Print($"[spike] outdoors on one field tile at most: {fieldMax}; tiles over 6: {string.Join(" ", over)}; plaza {sim.Layout.Plaza.X},{sim.Layout.Plaza.Y}");
        GD.Print($"[spike] {sim.State.Population} people at tick {sim.State.Tick} (year {sim.Clock.YearAt(sim.State.Tick)}), {sim.State.Houses.Count} houses, most on one tile: {max}, chaos {sim.State.Chaos:0}, house fires so far: {_fires.Count}");
    }

    private async Task Render(SpikeShot shot, SpikePack? pack, GameSession session)
    {
        var frame = new SpikeFrame();
        var font = GD.Load<FontFile>("res://assets/kenney-fonts/kenpixel.ttf");
        frame.Setup(shot, pack, session.Simulation, Seed, _fires, font);
        AddChild(frame);
        for (var i = 0; i < SettleFrames; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var image = frame.GetTexture().GetImage();
        var path = $"{_outDir}/{shot.File}";
        var error = image.SavePng(path);
        var counts = frame.Scene is { } scene ? $" drawn {scene.Counts.Drawn}, hidden by cap {scene.Counts.Hidden}" : string.Empty;
        GD.Print($"[spike] {shot.File}: {error}{counts} | {frame.Caption}");
        RemoveChild(frame);
        frame.QueueFree();
        if (error != Error.Ok)
        {
            throw new InvalidOperationException($"Could not save {path}: {error}");
        }
    }
}
