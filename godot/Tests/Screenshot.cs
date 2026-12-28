using Godot;

namespace StopPlayingGod.Tests;

/// <summary>
/// Developer tool (needs a real display or Xvfb, not --headless): fast-forwards the main scene and saves a
/// screenshot. Usage: godot --path godot res://Tests/Screenshot.tscn -- --years 30 --out shot.png [--laws] [--verdict] [--hour 12] [--board] [--prayer] [--playtest]
/// [--people 400] [--size 1920x1080] [--zoom 3] [--fire | --rebuild] [--plaza] [--lawbreak] [--smite | --bless | --riot | --lost | --emotes] [--tooltip] [--ties | --mourning]
/// [--card trial|confession|feud|ringleader|prophet] [--balloons Alert|Gossip]
/// (<c>--prayer</c> waits for the next prayer after those years, so the card and the petitioner's light are in the shot;
/// <c>--playtest</c> records a playtest log into user://playtests-screenshot, so REC and the end-of-run questions show;
/// <c>--people</c> waits for that population instead of the years; <c>--size</c> sets the window (borderless, at the
/// screen's corner); <c>--zoom</c> sets an integer art zoom centred on the town; <c>--fire</c> first finds, in a
/// separate headless run of seed 42 (deterministic, no commands), the hour three hours after the first fire (fires break
/// out at midnight, so this is a night shot), fast-forwards the game exactly there and frames the burning house at that
/// zoom; <c>--rebuild</c> does the same for the first daytime hour the building site on a burned plot is open. A fire
/// only happens in a full town, so the next site is always that rebuild: the two never share a frame (D91).
/// <c>--plaza</c> centres the zoom on the plaza; <c>--lawbreak</c> (with <c>--laws</c>) waits, an hour a frame in
/// daylight, for a villager who is on screen to break a law, centres on them with their red outline flash showing and
/// selects the adult nearest to them (D92). Effects (D93): <c>--smite</c> smites the adult nearest the town centre and
/// shoots 0.9 game hours later (bolt, flash, dust), <c>--bless</c> blesses the plaza and inspires the adult nearest six
/// tiles east of it and shoots 3 hours later; <c>--riot</c> waits for a riot (they break out at midnight) until its
/// rioters are out of doors with torches and anger, centred on the plaza; <c>--lost</c> waits until Core says the town is lost; <c>--emotes</c> centres on the plaza and waits, an hour a
/// frame, for at least four kinds of balloon on screen. Effects freeze while paused, so each is shot paused mid-effect.
/// <c>--cards</c> runs at 1× and blesses until three cards are open and one option costs more Divine Power than is
/// left, then shoots running (enabled and disabled options side by side).
/// <c>--card</c> waits for an open card of that kind (a trial with an accuser and a plea) by day and selects whom Find leads
/// to; <c>--balloons</c> waits, an hour a frame, until three balloons of that kind (one "…") show around the stockpile.
/// <c>--tooltip</c> rests the cursor on Bless (paused) so Godot's tooltip window is in the shot.
/// </summary>
public sealed partial class Screenshot : Node
{
    private Main _main = null!;
    private int _years = 20;
    private string _out = "user://screenshot.png";
    private bool _board;
    private bool _verdict;
    private bool _laws;
    private bool _prayer;
    private bool _playtest;
    private int _settleFrames = -1;
    private int _hour = -1;
    private int _people;
    private int _zoom;
    private bool _fire;
    private bool _rebuild;
    private Vector2I _size;
    private (Spg.Core.Model.TilePos Tile, long Tick)? _burned;
    private long _fireTick = -1;
    private bool _plaza;
    private bool _lawbreak;
    private int? _breaker;
    private bool _smite;
    private bool _bless;
    private bool _riot;
    private bool _lost;
    private bool _emotes;
    private bool _cards;
    private bool _tooltip;
    private bool _ties;
    private bool _mourning;
    private int? _mourner;
    private string? _card;
    private EmoteKind? _balloons;
    private int _cardFrames;
    private bool _redacted;
    private long _riotTick = -1;
    private bool _riotArmed;
    private double _effectAt = -1;
    private Vector2? _focus;
    private int _acted;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--years": _years = int.Parse(args[++i]); break;
                case "--out": _out = args[++i]; break;
                case "--verdict": _verdict = true; break;
                case "--laws": _laws = true; break;
                case "--hour": _hour = int.Parse(args[++i]); break;
                case "--board": _board = true; break;
                case "--prayer": _prayer = true; break;
                case "--playtest": _playtest = true; break;
                case "--people": _people = int.Parse(args[++i]); break;
                case "--zoom": _zoom = int.Parse(args[++i]); break;
                case "--fire": _fire = true; break;
                case "--rebuild": _rebuild = _fire = true; break;
                case "--plaza": _plaza = true; break;
                case "--lawbreak": _lawbreak = true; break;
                case "--smite": _smite = true; break;
                case "--bless": _bless = true; break;
                case "--riot": _riot = true; break;
                case "--lost": _lost = true; break;
                case "--emotes": _emotes = true; break;
                case "--cards": _cards = true; break;
                case "--tooltip": _tooltip = true; break;
                case "--ties": _ties = true; break; // selects whoever has the most lines to people outdoors
                case "--mourning": _mourning = true; break; // waits for a death by day and frames a mourner's house
                case "--card": _card = args[++i]; break;
                case "--balloons": _balloons = Enum.Parse<EmoteKind>(args[++i]); break;
                case "--size":
                    var wh = args[++i].Split('x');
                    _size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1]));
                    break;
            }
        }

        if (_size != Vector2I.Zero)
        {
            var window = GetWindow();
            window.Borderless = true;
            window.Position = DisplayServer.ScreenGetPosition();
            window.Size = _size;
            GD.Print($"Window {window.Size.X}x{window.Size.Y} on a {DisplayServer.ScreenGetSize().X}x{DisplayServer.ScreenGetSize().Y} screen");
        }

        _main = GD.Load<PackedScene>("res://Scenes/Main.tscn").Instantiate<Main>();
        _main.FixedSeed = 42;
        _main.PlaytestEnabled = _playtest; // screenshots are not playtests unless asked
        _main.PlaytestFolder = "user://playtests-screenshot";
        _main.ArchiveFolder = null; // screenshots never write into the player's user://runs (D94)
        _main.TurboTicksPerFrame = 150;
        if (_fire)
        {
            _fireTick = FindMoment();
        }

        AddChild(_main);
        _main.Session.On<Spg.Core.Events.HouseBurned>(e => _burned = (e.Tile, e.Tick));
        _main.Session.On<Spg.Core.Events.LawBroken>(e => _breaker ??= e.VillagerId);
        _main.Session.On<Spg.Core.Events.DeathMourned>(e => _mourner = _mourning ? e.MournerIds[0] : null);
        _main.Session.On<Spg.Core.Events.RiotBroke>(e => _riotTick = e.Tick);
        _main.Session.On<Spg.Core.Events.VillagerSmitten>(_ => _effectAt = _main.Clock.Now);
        _main.Session.On<Spg.Core.Events.InspirationGiven>(_ => _effectAt = _main.Clock.Now);
        if (_laws)
        {
            foreach (var law in _main.Sim.Config.Laws.Definitions)
            {
                _main.Sim.Enqueue(new Spg.Core.Commands.SetLawCommand(law.Id, true));
            }
        }
    }

    public override void _Process(double delta)
    {
        var sim = _main.Sim;
        if (_settleFrames < 0)
        {
            if (!_fire && (_people > 0 ? sim.State.Population < _people : sim.Clock.YearAt(sim.State.Tick) < _years))
            {
                return;
            }

            if (_fire && sim.State.Tick < _fireTick)
            {
                // Effects follow game time (D93): the fires of the skipped years are long out by the time of the shot.
                _main.TurboTicksPerFrame = (int)Math.Min(150, _fireTick - sim.State.Tick);
                return;
            }

            if (_fire && !IsMoment(sim))
            {
                throw new InvalidOperationException($"at tick {sim.State.Tick} the game does not show the fire and site the probe found");
            }

            if (_hour >= 0 && _acted == 0 && sim.Clock.HourOfDay(sim.State.Tick) != _hour)
            {
                _main.TurboTicksPerFrame = 1;
                return;
            }

            if (_lawbreak && !LawBreakerInSight(sim))
            {
                _main.TurboTicksPerFrame = 1;
                return;
            }

            if (_lost && !sim.State.IsLost)
            {
                _main.TurboTicksPerFrame = 24;
                return;
            }

            if (_riot && !RiotInSight(sim))
            {
                _main.TurboTicksPerFrame = 1;
                return;
            }

            if ((_smite || _bless) && !Acted(sim))
            {
                return;
            }

            if (_emotes && !ManyEmotes(sim))
            {
                return;
            }

            if (_cards && !CardsReady(sim))
            {
                return;
            }

            if (_prayer && (sim.State.Demands.Count == 0 || (_hour >= 0 && sim.Clock.HourOfDay(sim.State.Tick) != _hour)) && !sim.State.TownLost)
            {
                _main.TurboTicksPerFrame = 1;
                return;
            }

            if ((_card is not null && !CardInSight(sim)) || (_balloons is not null && !BalloonsInSight(sim)))
            {
                _main.TurboTicksPerFrame = 1;
                return;
            }

            if (_mourning && !MournerInSight(sim))
            {
                _main.TurboTicksPerFrame = 1;
                return;
            }

            _main.TurboTicksPerFrame = 0;
            _main.SetSpeed(_cards ? 1 : 0);
            if (_lawbreak)
            {
                _main.Villagers.ClearLawFlashes();
            }

            int? adult = _prayer || _cards || _smite || _bless || _emotes || _riot ? null : _lawbreak ? NearestAdult(sim, _breaker!.Value) : sim.State.Villagers.FirstOrDefault(v => v.Stage == Spg.Core.Model.LifeStage.Adult)?.Id;
            if (_ties)
            {
                adult = MostTied(sim);
                _focus = _main.Villagers.PositionOf(adult.Value);
                if (!_main.Hud.LegendExpanded)
                {
                    _main.Hud.ToggleLegend(); // its last row explains the lines
                }
            }

            if (_card is not null)
            {
                adult = sim.State.Demands.Open.First(IsCard).SubjectId;
                _focus = _main.Villagers.PositionOf(adult!.Value);
            }

            _main.Villagers.Select(_balloons is null ? _mourner ?? adult : null);
            _main.Hud.Board.Expanded = _board;
            if (_tooltip)
            {
                // Godot's tooltip is its own window; the shot proves it is drawn in the pixel theme (B01, D97).
                var at = _main.Hud.BlessButton.GetGlobalRect().GetCenter();
                Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
            }

            if (_verdict)
            {
                _main.FxTimeScale = 0.01f;
                _main.UseReset();
            }

            if (_zoom > 0)
            {
                var camera = _main.Camera;
                var map = new TileMapping(Main.TileSize, _main.Catalog.TilePixels);
                var at = _burned is { } fire && _fire ? map.HouseCentre(fire.Tile)
                    : _lawbreak ? _main.Villagers.PositionOf(_breaker!.Value)!.Value
                    : _focus is { } focus ? focus
                    : map.Centre(_plaza || _riot || _emotes ? sim.Layout.Plaza : sim.Layout.Centre);
                camera.LookAt(at, _zoom / map.ArtScale);
            }

            _settleFrames = _cards ? 2 : 90;
            return;
        }

        if (--_settleFrames > 0)
        {
            if (_settleFrames == 1 && _breaker is { } breaker && _lawbreak)
            {
                // The flash runs in real seconds and blinks; refresh it for the real law-breaker so the shot shows it lit.
                _main.Villagers.FlashLawBroken(breaker);
            }

            return;
        }

        if (_cards && !CardsReady(sim))
        {
            _settleFrames = -1; // a card closed while the shot settled: wait for three again
            return;
        }

        if (_playtest && _main.Playtest.LastJsonPath is { } log && _main.Playtest.EndPanel.Showing && !_redacted)
        {
            // Shots go into the repo: name the user-data folder generically, not by this machine's profile path.
            _main.Playtest.EndPanel.ShowFor(@"%APPDATA%\Godot\app_userdata\STOP PLAYING GOD!\playtests-screenshot",
                System.IO.Path.GetFileNameWithoutExtension(log) + ".json / .md", saved: true);
            _redacted = true;
            _settleFrames = 2; // a frame for the label to lay out
            return;
        }

        var image = GetViewport().GetTexture().GetImage();
        var error = image.SavePng(_out);
        GD.Print($"Effects: {_main.Fx.ActiveBursts} bursts, {_main.Fx.ActiveParticles} particles, {_main.Fx.Torches} torches; {_main.Emotes.ShownCount} balloons shown of {_main.Emotes.Active}");
        GD.Print($"Saved {_out}: {error} ({image.GetWidth()}x{image.GetHeight()}, year {sim.Clock.YearAt(sim.State.Tick)}, {sim.State.Population} people, " +
                 $"{sim.State.Houses.Count} houses, map viewport {_main.MapViewportSize.X}x{_main.MapViewportSize.Y} for a {_main.MapRect.Size.X}x{_main.MapRect.Size.Y} map at scale {_main.MapPixelScale:0.###}, " +
                 $"art zoom {_main.Camera.ArtZoom:0.###})");
        GetTree().Quit(error == Error.Ok ? 0 : 1);
    }

    /// <summary>
    /// <c>--cards</c>: at 1×, a blessing every second while Divine Power can pay for every option on the cards; ready
    /// once three cards are open and one of their options costs more than is left while another is still affordable.
    /// </summary>
    private bool CardsReady(Spg.Core.Simulation sim)
    {
        _main.TurboTicksPerFrame = 0;
        if (_main.Speed <= 0)
        {
            _main.SetSpeed(1);
        }

        var power = sim.State.DivinePower;
        var costs = sim.State.Demands.Open.SelectMany(d => d.Options).Where(o => o.Choosable).Select(o => o.Cost).ToList();
        if (_main.Hud.Rail.VisibleCards >= 3 && costs.Any(c => c > power) && costs.Any(c => c <= power))
        {
            return true;
        }

        if (++_cardFrames % 30 == 0 && power >= sim.Config.DivinePower.BlessCost && costs.Append(0).Max() <= power)
        {
            _main.UseBless();
        }

        return false;
    }

    /// <summary>
    /// <c>--smite</c> / <c>--bless</c>: runs at 1× (Core refuses powers while paused), uses the power once, and is done
    /// 0.9 (smite) or 3 (bless + inspire) game hours after it landed – the shot is then taken paused, mid-effect.
    /// </summary>
    private bool Acted(Spg.Core.Simulation sim)
    {
        var map = new TileMapping(Main.TileSize, _main.Catalog.TilePixels);
        if (_acted == 0)
        {
            _main.TurboTicksPerFrame = 0;
            _main.SetSpeed(1);
            _main.Camera.LookAt(map.Centre(sim.Layout.Plaza), 3 / map.ArtScale);
            if (_bless)
            {
                _main.Villagers.Select(null);
                _main.UseBless();
            }

            _acted = 1;
            return false;
        }

        if (_acted == 1)
        {
            var aim = _smite ? map.Centre(sim.Layout.Centre) + new Vector2(0, 2 * Main.TileSize) : map.Centre(sim.Layout.Plaza) + new Vector2(6 * Main.TileSize, 0);
            if (NearestTo(sim, aim, _smite ? 0 : 4) is not { } target || sim.Context.FindVillager(target) is not { } villager)
            {
                return false;
            }

            _main.Villagers.Select(target);
            if (_smite)
            {
                _focus = _main.Villagers.PositionOf(target);
                _main.UseSmite();
            }
            else
            {
                _main.UseInspire();
                _focus = (map.Centre(sim.Layout.Plaza) + map.Centre(villager.Tile)) / 2;
            }

            _acted = 2;
            return false;
        }

        _main.Villagers.Select(null);
        return _effectAt >= 0 && _main.Clock.Now - _effectAt >= (_smite ? 0.9 : 3);
    }

    /// <summary>
    /// <c>--emotes</c>: an hour a frame by day until the plaza view at 3× shows balloons of at least four kinds (or,
    /// after two in-game weeks, the best moment so far is good enough).
    /// </summary>
    private bool ManyEmotes(Spg.Core.Simulation sim)
    {
        _main.TurboTicksPerFrame = 1;
        if (_acted++ == 0)
        {
            var map = new TileMapping(Main.TileSize, _main.Catalog.TilePixels);
            _main.Camera.LookAt(map.Centre(sim.Layout.Plaza), 3 / map.ArtScale);
            return false;
        }

        var emotes = _main.Emotes;
        var kinds = Enumerable.Range(0, emotes.ShownCount).Select(i => emotes.Shown(i).Kind).Distinct().Count();
        var hour = sim.Clock.HourOfDay(sim.State.Tick);
        return (hour is >= 8 and <= 18 && kinds >= 4) || _acted > 24 * 14;
    }

    private bool IsCard(Spg.Core.Model.Demand demand) =>
        demand.KindId == _card && demand is not Spg.Core.Model.Trial { AccuserId: null } and not Spg.Core.Model.Trial { PleaderId: null };

    /// <summary><c>--card</c>: open, by day, with whom it is about out of doors.</summary>
    private bool CardInSight(Spg.Core.Simulation sim) => sim.Clock.HourOfDay(sim.State.Tick) is >= 9 and <= 17
        && sim.State.Demands.Open.FirstOrDefault(IsCard) is { SubjectId: { } subject } && _main.Villagers.IsDrawn(subject);

    /// <summary><c>--balloons</c>: at least three of that kind (or one tale on its way) on screen around the stockpile.</summary>
    private bool BalloonsInSight(Spg.Core.Simulation sim)
    {
        var map = new TileMapping(Main.TileSize, _main.Catalog.TilePixels);
        _focus = map.Centre(sim.Layout.Stockpile);
        _main.Camera.LookAt(_focus.Value, Math.Max(1, _zoom) / map.ArtScale);
        var emotes = _main.Emotes;
        return Enumerable.Range(0, emotes.ShownCount).Count(i => emotes.Shown(i).Kind == _balloons) >= (_balloons == EmoteKind.Gossip ? 1 : 3);
    }

    /// <summary>The grown-up with friends and the most ties and close family outdoors right now.</summary>
    private int MostTied(Spg.Core.Simulation sim) => sim.State.Villagers
        .Where(v => v.Stage != Spg.Core.Model.LifeStage.Child && _main.Villagers.IsDrawn(v.Id))
        .OrderByDescending(v => v.Ties.Count(t => _main.Villagers.IsDrawn(t.OtherId))
            + Math.Min(3, sim.State.Villagers.Count(o => o.Id != v.Id && _main.Villagers.IsDrawn(o.Id) && Spg.Core.World.FamilyRules.AreKin(v, o))))
        .First().Id;

    /// <summary>By day, someone whose house shows a sad balloon and who is kneeling at the temple or at home.</summary>
    private bool MournerInSight(Spg.Core.Simulation sim)
    {
        if (_mourner is not { } id)
        {
            return false;
        }

        if (sim.Context.FindVillager(id) is not { HomeId: { } home } v || !_main.Emotes.HasHouseEmote(home))
        {
            _mourner = null;
            return false;
        }

        var map = new TileMapping(Main.TileSize, _main.Catalog.TilePixels);
        _focus = map.HouseCentre(sim.State.Houses.First(h => h.Id == home).Tile);
        return sim.Clock.HourOfDay(sim.State.Tick) is >= 7 and <= 18 && v.Activity == Spg.Core.Model.Activity.Mourn;
    }

    /// <summary>A riot whose people are outside: at least two torches and three anger balloons on screen.</summary>
    private bool RiotInSight(Spg.Core.Simulation sim)
    {
        if (!_riotArmed)
        {
            _riotArmed = true;
            _riotTick = -1; // only riots from now on
            var map = new TileMapping(Main.TileSize, _main.Catalog.TilePixels);
            _main.Camera.LookAt(map.Centre(sim.Layout.Plaza), 3 / map.ArtScale);
        }

        if (_riotTick < 0)
        {
            return false;
        }

        if (sim.State.Tick - _riotTick > VillagersLayer.RiotHours)
        {
            _riotTick = -1;
            return false;
        }

        var emotes = _main.Emotes;
        var angry = Enumerable.Range(0, emotes.ShownCount).Count(i => emotes.Shown(i).Kind == EmoteKind.Anger);
        return _main.Fx.Torches >= 2 && angry >= 3;
    }

    /// <summary>
    /// The drawn adult whose Core tile is nearest to a world point (powers aim at Core's tile, not at
    /// where the walker is drawn on its way there).
    /// </summary>
    private int? NearestTo(Spg.Core.Simulation sim, Vector2 at, int awayFromPlaza = 0)
    {
        var map = new TileMapping(Main.TileSize, _main.Catalog.TilePixels);
        var plaza = sim.Layout.Plaza;
        return sim.State.Villagers
            .Where(v => v.Stage == Spg.Core.Model.LifeStage.Adult && _main.Villagers.IsDrawn(v.Id))
            .Where(v => Math.Max(Math.Abs(v.Tile.X - plaza.X), Math.Abs(v.Tile.Y - plaza.Y)) >= awayFromPlaza)
            .OrderBy(v => map.Centre(v.Tile).DistanceSquaredTo(at))
            .Select(v => (int?)v.Id)
            .FirstOrDefault();
    }

    /// <summary>Three hours into a fire (<c>--fire</c>), or a burned plot's rebuild site open by day (<c>--rebuild</c>).</summary>
    private bool IsMoment(Spg.Core.Simulation sim)
    {
        if (_burned is not { } fire)
        {
            return false;
        }

        var rebuilding = sim.State.Construction?.Tile == fire.Tile;
        return _rebuild
            ? rebuilding && sim.Clock.HourOfDay(sim.State.Tick) is >= 9 and <= 16
            : !rebuilding && sim.State.Tick - fire.Tick == 3;
    }

    /// <summary>The first tick (within 150 years) of the asked moment in a probe run of seed 42.</summary>
    private long FindMoment()
    {
        using var probe = new GameSession(Spg.Core.Config.ConfigLoader.LoadDefault(), 42);
        probe.On<Spg.Core.Events.HouseBurned>(e => _burned = (e.Tile, e.Tick));
        var sim = probe.Simulation;
        while (!sim.State.RunEnded && sim.State.Tick < sim.Clock.TicksPerYear * 150)
        {
            sim.Tick();
            if (IsMoment(sim))
            {
                GD.Print($"Probe: {(_rebuild ? "rebuilding" : "burning")} house at {_burned!.Value.Tile} (fire at tick {_burned.Value.Tick}), tick {sim.State.Tick}, year {sim.Clock.YearAt(sim.State.Tick)}");
                _burned = null;
                return sim.State.Tick;
            }
        }

        throw new InvalidOperationException($"seed 42 has no daytime {(_rebuild ? "rebuild" : "fire")} in {sim.Clock.YearAt(sim.State.Tick)} years");
    }

    /// <summary>The first law broken by daylight by someone drawn on the map (the earlier ones are forgotten).</summary>
    private bool LawBreakerInSight(Spg.Core.Simulation sim)
    {
        if (_breaker is not { } id)
        {
            return false;
        }

        if (sim.Clock.HourOfDay(sim.State.Tick) is >= 9 and <= 16 && _main.Villagers.IsDrawn(id))
        {
            return true;
        }

        _breaker = null;
        return false;
    }

    private int? NearestAdult(Spg.Core.Simulation sim, int near)
    {
        var at = _main.Villagers.PositionOf(near)!.Value;
        return sim.State.Villagers
            .Where(v => v.Id != near && v.Stage == Spg.Core.Model.LifeStage.Adult && _main.Villagers.IsDrawn(v.Id))
            .OrderBy(v => _main.Villagers.PositionOf(v.Id)!.Value.DistanceSquaredTo(at))
            .Select(v => (int?)v.Id)
            .FirstOrDefault();
    }
}
