using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Spg.Core.Commands;
using Spg.Core.Events;

namespace StopPlayingGod.Tests;

/// <summary>
/// QA-only helper for the v0.2-preview release gate (qa/v0.2-preview). It plays the real main scene with synthetic
/// keyboard and mouse events pushed through <see cref="Input.ParseInputEvent"/> (the same path real input takes), so the
/// controls, the demand rail, pause, THE RESET, the Verdict and a second run can be checked and screenshotted without a
/// person at the keyboard. It only observes and reports ("[qa] ID PASS|FAIL|INFO: …"); it never changes a rule.
/// Usage (needs a display): godot --path godot res://Tests/QaRun.tscn --no-playtest-log --no-archive -- --out-dir &lt;abs dir&gt; [--part main|hunt|sizes]
/// </summary>
public sealed partial class QaRun : Node
{
    private Main _main = null!;
    private string _dir = "user://qa";
    private string _part = "main";
    private readonly List<string> _lines = new();
    private readonly List<string> _rejected = new();
    private int _timeouts;
    private int _answers;
    private int _echoes;
    private readonly HashSet<string> _kinds = new();
    private int _maxOpen;
    private int _fails;
    private bool _respectFlags;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--out-dir": _dir = args[++i]; break;
                case "--part": _part = args[++i]; break;
                case "--respect-flags": _respectFlags = true; break;
            }
        }

        _respectFlags |= OS.GetCmdlineArgs().Contains("--respect-flags");
        DirAccess.MakeDirRecursiveAbsolute(_dir);
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://Scenes/Main.tscn").Instantiate<Main>();
        _main.FixedSeed = 42;
        if (!_respectFlags)
        {
            _main.PlaytestEnabled = false; // QA parts that test the log itself leave it to the launch's flags
        }

        _main.ArchiveFolder = null;
        _main.RunStarted += Subscribe;
        AddChild(_main); // RunStarted fires inside, which subscribes once
        _ = Run();
    }

    private void Subscribe(GameSession session)
    {
        session.On<DemandTimedOut>(_ => _timeouts++);
        session.On<DemandAnswered>(_ => _answers++);
        session.On<DemandRaised>(e => _kinds.Add(e.Kind));
        session.On<EchoFired>(e => { _echoes++; Info("ECHO", e.Text); });
        session.On<CommandRejected>(e => _rejected.Add($"{e.Command}: {e.Reason}"));
        SubscribeRecheck(session);
    }

    public override void _Process(double delta)
    {
        if (_main.Sim is { } sim)
        {
            _maxOpen = System.Math.Max(_maxOpen, sim.State.Demands.Count);
        }
    }

    private async Task Run()
    {
        try
        {
            Info("ENV", $"screen {DisplayServer.ScreenGetSize()}, window {GetWindow().Size}, part {_part}");
            await Frames(20);
            switch (_part)
            {
                case "hunt": await Hunt(); break;
                case "sizes": await Sizes(); break;
                case "arrows": await Arrows(); break;
                case "hunt2": await HuntTail(); break;
                case "recheck": await Recheck(); break;
                case "log": await LogPart(); break;
                case "hunt3": await Hunt3(); break;
                case "tooltip": await TooltipFlips(); break;
                default: await MainLoop(); break;
            }
        }
        catch (System.Exception e)
        {
            Fail("QA", $"helper threw {e.GetType().Name}: {e.Message}");
        }

        Info("SUMMARY", $"{_fails} failed checks; answers {_answers}, timeouts {_timeouts}, echoes {_echoes}, kinds [{string.Join(",", _kinds)}], max open {_maxOpen}, rejected {_rejected.Count}");
        System.IO.File.WriteAllLines(System.IO.Path.Combine(ProjectSettings.GlobalizePath(_dir), $"qarun_{_part}.txt"), _lines);
        GetTree().Quit(_fails == 0 ? 0 : 3);
    }

    // ------------------------------------------------------------------ the full loop

    private async Task MainLoop()
    {
        var sim = _main.Sim;
        await Shot("L01_first_frame");
        Check("L01", sim.State.Population == 2 && sim.State.Houses.Count == 1, $"population {sim.State.Population}, houses {sim.State.Houses.Count}, food {sim.State.Food:0}, power {sim.State.DivinePower:0}");

        // Pause / resume (Space).
        await Tap(Key.Key2);
        await Seconds(1);
        await Tap(Key.Space);
        var tick = sim.State.Tick;
        await Seconds(1.5);
        Check("L02", _main.Speed == 0 && sim.State.Tick == tick, $"speed {_main.Speed}, tick {tick} -> {sim.State.Tick} while paused");
        await Shot("L02_paused");
        await Tap(Key.Space);
        await Seconds(1);
        Check("L03", _main.Speed > 0 && sim.State.Tick > tick, $"speed {_main.Speed}, tick {tick} -> {sim.State.Tick} after resume");

        // Speeds 1–4.
        var expected = new[] { 0.75, 1, 2, 4 };
        for (var i = 0; i < 4; i++)
        {
            await Tap(Key.Key1 + i);
            Check($"L04.{i + 1}", System.Math.Abs(_main.Speed - expected[i]) < 1e-6, $"key {i + 1} -> speed {_main.Speed}");
        }

        await Shot("L04_speed_4x");
        await Tap(Key.Key2);

        // Laws: click the first law toggle on, then off.
        var law = _main.Hud.PowerButtons.First();
        var lawId = sim.Config.Laws.Definitions[0].Id;
        await Click(Centre(law));
        await Frames(5);
        await Seconds(0.6);
        var on = sim.State.IsLawActive(lawId);
        await Shot("L05_law_on");
        await Click(Centre(law));
        await Seconds(0.6);
        Check("L05", on && !sim.State.IsLawActive(lawId), $"{lawId}: on after click {on}, off after second click {!sim.State.IsLawActive(lawId)}");

        // Fast-forward to year 3 so there is some power and people to aim at.
        await Turbo(() => sim.Clock.YearAt(sim.State.Tick) >= 3);
        await Tap(Key.Key1);

        // Click a villager on the map (K11).
        var adult = sim.State.Villagers.First(v => v.Stage == Spg.Core.Model.LifeStage.Adult && _main.Villagers.IsDrawn(v.Id));
        _main.Camera.LookAt(_main.Villagers.PositionOf(adult.Id)!.Value, _main.Camera.Zoom.X);
        await Seconds(0.8);
        var at = _main.WorldToScreen(_main.Villagers.PositionOf(adult.Id)!.Value);
        await Click(at);
        await Frames(3);
        Check("K11", _main.Villagers.SelectedId is not null, $"map click at {at} selected {_main.Villagers.SelectedId} (aimed at {adult.Id}); inspector: {Flat(_main.Hud.InspectorText, 160)}");
        await Shot("K11_villager_selected");

        // Bless (B), Inspire (I), Smite (X).
        var power = sim.State.DivinePower;
        await Tap(Key.B);
        await Seconds(0.8);
        Check("L06", sim.State.DivinePower < power, $"B: power {power:0.0} -> {sim.State.DivinePower:0.0}; feed '{_main.Hud.Feed.Latest}'");
        await Shot("L06_bless");
        await Turbo(() => sim.State.DivinePower >= 40, 60);
        await Tap(Key.Key1);
        power = sim.State.DivinePower;
        await Tap(Key.I);
        await Seconds(0.8);
        Check("L08", sim.State.DivinePower < power, $"I: power {power:0.0} -> {sim.State.DivinePower:0.0}; feed '{_main.Hud.Feed.Latest}'");
        await Shot("L08_inspire");
        await Turbo(() => sim.State.DivinePower >= 40, 60);
        await Tap(Key.Key1);
        var victim = sim.State.Villagers.First(v => v.Stage == Spg.Core.Model.LifeStage.Adult && _main.Villagers.IsDrawn(v.Id));
        _main.SelectVillager(victim.Id);
        await Seconds(0.3);
        var pop = sim.State.Population;
        await Tap(Key.X);
        await Seconds(0.5);
        await Shot("L07_smite");
        Check("L07", sim.Context.FindVillager(victim.Id) is null, $"X on {victim.Id}: population {pop} -> {sim.State.Population}; feed '{_main.Hud.Feed.Latest}'");

        // Esc, L, V, C, WASD, wheel, right-drag.
        _main.SelectVillager(sim.State.Villagers[0].Id);
        await Frames(2);
        await Tap(Key.Escape);
        Check("K04", _main.Villagers.SelectedId is null, $"Esc -> selected {_main.Villagers.SelectedId?.ToString() ?? "none"}");
        var legend = _main.Hud.LegendExpanded;
        await Tap(Key.L);
        Check("K06", _main.Hud.LegendExpanded != legend, $"L: legend {legend} -> {_main.Hud.LegendExpanded}");
        await Shot("K06_legend_toggled");
        await Tap(Key.L);
        await Tap(Key.V);
        Check("K07", _main.Hud.Board.Expanded, $"V: board open {_main.Hud.Board.Expanded}");
        await Shot("K07_board_open");
        await Tap(Key.V);
        var cam = _main.Camera.Position;
        await Hold(Key.D, 0.6);
        await Hold(Key.S, 0.6);
        Check("K08", _main.Camera.Position != cam, $"WASD: camera {cam} -> {_main.Camera.Position}");
        cam = _main.Camera.Position;
        await Hold(Key.Left, 0.6);
        Check("K08b", _main.Camera.Position != cam, $"arrows: camera {cam} -> {_main.Camera.Position}");
        var zoom = _main.Camera.Zoom;
        var mid = _main.MapRect.GetCenter();
        await Wheel(mid, MouseButton.WheelUp);
        await Seconds(0.5);
        Check("K09", _main.Camera.Zoom != zoom, $"wheel up: zoom {zoom.X:0.###} -> {_main.Camera.Zoom.X:0.###}");
        cam = _main.Camera.Position;
        await Drag(mid, mid + new Vector2(120, 60), MouseButton.Right);
        await Seconds(0.3);
        var afterRight = _main.Camera.Position;
        await Drag(mid, mid + new Vector2(-120, -60), MouseButton.Middle);
        await Seconds(0.3);
        Check("K10", afterRight != cam && _main.Camera.Position != afterRight, $"right-drag {cam} -> {afterRight}; middle-drag -> {_main.Camera.Position}");
        await Tap(Key.C);
        await Seconds(1);
        await Shot("K05_recentred");
        Info("K05", $"C: camera at {_main.Camera.Position}, zoom {_main.Camera.Zoom.X:0.###}, manual {_main.Camera.Manual}");
        await Tap(Key.G);
        await Tap(Key.T);
        await Tap(Key.N);
        Info("K13", $"G/T/N with the log off: feed '{_main.Hud.Feed.Latest}', REC visible {_main.Hud.RecLabel.Visible}");

        // Hover tooltip on a HUD button.
        var bless = _main.Hud.PowerButtons.Reverse().Skip(3).First();
        await Move(Centre(bless));
        await Seconds(1.6);
        await Shot("K12_hover_tooltip_bless");

        // Demands: wait for the first card (design: about year 8).
        await Turbo(() => sim.State.Demands.Count > 0);
        var first = sim.State.Demands.Open[0];
        Info("D15", $"first demand '{first.Title}' ({first.KindId}) raised in year {sim.Clock.YearAt(first.RaisedTick)}");
        await Tap(Key.Key2);
        await Seconds(1);
        await Shot("D04_first_card_1x");
        LogRail("D04");
        await Tap(Key.Key4);
        await Seconds(0.4);
        await Shot("D02_card_4x");
        LogRail("D02");
        await Tap(Key.Key2);

        // Find, inspector facts.
        var slot = SlotWithFind();
        if (slot >= 0)
        {
            await Click(Centre(_main.Hud.Rail.FindRect(slot)));
            await Seconds(0.8);
            Check("D05", _main.Villagers.SelectedId is not null, $"Find on slot {slot} selected {_main.Villagers.SelectedId}; inspector: {Flat(_main.Hud.InspectorText, 400)}");
            await Shot("D05_find_inspector");
        }
        else
        {
            Info("D05", "no card with a Find button yet");
        }

        // Answer by a real click on an option.
        var answered = await AnswerFirstAffordable("L09");

        // Pause with a card open: greyed buttons, countdown, a power and an answer are refused, Reset is allowed later.
        await Turbo(() => sim.State.Demands.Count > 0, 24);
        await Tap(Key.Key2);
        await Seconds(0.5);
        await Tap(Key.Space);
        await Seconds(0.3);
        var d = sim.State.Demands.Open[0];
        var s = _main.Hud.Rail.SlotOf(d.Id);
        var opt = d.Options.First(o => o.Choosable).Id;
        var t0 = sim.State.Tick;
        var p0 = sim.State.DivinePower;
        var greyed = !_main.Hud.Rail.CanPress(s, opt);
        await Move(Centre(_main.Hud.Rail.OptionRect(s, opt)));
        await Seconds(1.6);
        await Shot("D08_paused_card_tooltip");
        await Click(Centre(_main.Hud.Rail.OptionRect(s, opt)));
        await Tap(Key.B);
        await Seconds(1.5);
        var stillOpen = sim.State.Demands.Open.Any(x => x.Id == d.Id);
        Check("D08", greyed && _main.Hud.PowersHeld, $"paused: option '{opt}' greyed {greyed}, powers/laws held {_main.Hud.PowersHeld}, seconds label '{CardSeconds(s)}'");
        Check("D09", stillOpen && sim.State.Tick == t0 && System.Math.Abs(sim.State.DivinePower - p0) < 1e-9, $"paused click + B: card still open {stillOpen}, tick {t0}->{sim.State.Tick}, power {p0:0.0}->{sim.State.DivinePower:0.0}, feed '{_main.Hud.Feed.Latest}', rejected {_rejected.Count}");
        await Move(Centre(_main.Hud.PowerButtons.Reverse().Skip(3).First()));
        await Seconds(1.6);
        await Shot("D08_paused_bless_tooltip");
        await Tap(Key.Space);

        // Timeouts: run at 4x without answering until a card times out.
        var before = _timeouts;
        await Tap(Key.Key4);
        await Until(() => _timeouts > before, 60);
        Check("L10", _timeouts > before, $"timeouts {before} -> {_timeouts}; feed '{_main.Hud.Feed.Latest}'");
        await Shot("D03_after_timeout_feed");

        // Up to three cards, never more – fast-forward far into the town.
        await Turbo(() => sim.State.Demands.Count >= 3 || sim.State.IsLost, 24);
        await Tap(Key.Key2);
        await Seconds(0.5);
        await Shot("D01_three_cards");
        LogRail("D01");
        Info("D06", $"top bar: {Flat(TopBarText(), 300)}");
        await Turbo(() => sim.Clock.YearAt(sim.State.Tick) >= 45 || sim.State.IsLost, 24);
        Check("D01", _maxOpen <= 3, $"max open demands seen {_maxOpen}; kinds seen [{string.Join(",", _kinds)}]");
        Check("D12", _kinds.Count >= 3, $"kinds raised so far [{string.Join(",", _kinds)}]");
        await Tap(Key.Key2);
        await Seconds(1);
        await Shot("A02_town_year45");

        // THE RESET: one click arms only; a second ends the run. Done paused with cards open (Reset is allowed paused).
        await Turbo(() => sim.State.Demands.Count >= 2 || sim.State.IsLost, 6);
        await Tap(Key.Key2);
        await Seconds(0.3);
        await Tap(Key.Space);
        var open = sim.State.Demands.Count;
        var reset = _main.Hud.PowerButtons.Last();
        await Click(Centre(reset));
        await Seconds(0.5);
        var armedOnly = !sim.State.RunEnded;
        await Shot("L11_reset_armed");
        await Click(Centre(reset));
        await Seconds(2.5);
        Check("L11", armedOnly && sim.State.RunEnded && _main.IsShowingVerdict, $"first click ended run: {!armedOnly}; after second: ended {sim.State.RunEnded}, verdict {_main.IsShowingVerdict}; {open} cards were open (paused)");
        await Shot("L12_verdict");
        var v = _main.Verdict.Current;
        Check("L12", v is not null && v.Reasons.Count is >= 3 and <= 5, $"verdict {v?.Outcome} '{v?.Title}', {v?.Reasons.Count} reasons: {string.Join(" | ", v?.Reasons ?? System.Array.Empty<string>())}");
        Info("D10", $"rail on verdict: {_main.Hud.Rail.VisibleCards} cards drawn, {sim.State.Demands.Count} open in Core");

        // Keys on the Verdict screen.
        foreach (var k in new[] { Key.Space, Key.Key4, Key.B, Key.X, Key.I, Key.V, Key.L, Key.C, Key.Escape, Key.W })
        {
            await Tap(k);
        }

        await Seconds(0.5);
        Check("P03", _main.IsShowingVerdict, $"after keys on the Verdict: still showing {_main.IsShowingVerdict}, speed {_main.Speed}, board {_main.Hud.Board.Expanded}");
        await Shot("P03_verdict_after_keys");

        // Begin a new world (by clicking the Verdict button).
        var button = FindButton(_main.Verdict, "Begin a new world");
        await Click(Centre(button!));
        await Seconds(1.5);
        sim = _main.Sim;
        await Shot("L13_new_world");
        Check("L13", sim.State.Population == 2 && sim.State.Tick < 200 && !_main.IsShowingVerdict, $"new run: population {sim.State.Population}, tick {sim.State.Tick}, seed {_main.Session.Seed}");
        Check("L14", _main.Hud.Rail.VisibleCards == 0 && sim.State.Demands.Count == 0 && _main.Villagers.SelectedId is null && !_main.Hud.Board.Expanded, $"leftovers: speed {_main.Speed} (paused {_main.Speed == 0}), rail {_main.Hud.Rail.VisibleCards}, selected {_main.Villagers.SelectedId?.ToString() ?? "none"}, board {_main.Hud.Board.Expanded}, legend {_main.Hud.LegendExpanded}, laws [{string.Join(",", sim.State.ActiveLaws)}], fx bursts {_main.Fx.ActiveBursts}, emotes {_main.Emotes.Active}, feed '{_main.Hud.Feed.Latest}'");

        // Second run: never reset – let the town be lost and end itself.
        if (_main.Speed == 0)
        {
            await Tap(Key.Space);
        }

        foreach (var lawDef in sim.Config.Laws.Definitions)
        {
            sim.Enqueue(new SetLawCommand(lawDef.Id, true));
        }

        await Turbo(() => sim.State.IsLost || sim.State.RunEnded, 24, 6000);
        await Tap(Key.Key2);
        await Seconds(1.5);
        await Shot("A03_lost_town");
        LogRail("D11pre");
        Info("A03", $"lost {sim.State.IsLost} in year {sim.Clock.YearAt(sim.State.Tick)}, population {sim.State.Population}, chaos {sim.State.Chaos:0}");
        var lostYear = sim.Clock.YearAt(sim.State.Tick);
        await Tap(Key.V);
        await Seconds(0.3);
        await Shot("H_board_in_lost_town");
        await Tap(Key.V);
        await Turbo(() => sim.State.RunEnded, 24, 20000);
        await Seconds(2.5);
        Check("L16", sim.State.RunEnded && _main.IsShowingVerdict, $"lost in year {lostYear}, ended by itself in year {sim.Clock.YearAt(sim.State.Tick)} (population {sim.State.Population}); verdict {_main.IsShowingVerdict} '{_main.Verdict.Current?.Title}'");
        Check("D11", _main.Hud.Rail.VisibleCards == 0, $"rail at the end of a lost run: {_main.Hud.Rail.VisibleCards} cards drawn, {sim.State.Demands.Count} open in Core");
        await Shot("L16_verdict_after_lost_town");
        Info("REJ", string.Join(" | ", _rejected.Distinct().Take(8)));
    }

    // ------------------------------------------------------------------ careless player

    private async Task Hunt()
    {
        var sim = _main.Sim;
        var rng = new System.Random(7);
        await Turbo(() => sim.State.Demands.Count >= 2, 24);
        await Tap(Key.Key2);

        // Two powers on the same frame, with a villager selected.
        _main.SelectVillager(sim.State.Villagers.First(v => v.Stage == Spg.Core.Model.LifeStage.Adult).Id);
        await Frames(2);
        var pop = sim.State.Population;
        var power = sim.State.DivinePower;
        Press(Key.B); Press(Key.X); Press(Key.I);
        await Frames(1);
        Release(Key.B); Release(Key.X); Release(Key.I);
        await Seconds(1);
        Info("H01", $"B+X+I same frame: population {pop}->{sim.State.Population}, power {power:0.0}->{sim.State.DivinePower:0.0}, feed '{_main.Hud.Feed.Latest}'");
        await Shot("H01_three_powers_one_frame");

        // Pause and answer on the same frame, both orders.
        await Turbo(() => sim.State.Demands.Count >= 2, 24);
        await Tap(Key.Key2);
        await Seconds(0.3);
        var d = sim.State.Demands.Open[0];
        var slot = _main.Hud.Rail.SlotOf(d.Id);
        var opt = d.Options.First(o => o.Choosable && o.Cost <= sim.State.DivinePower).Id;
        var at = Centre(_main.Hud.Rail.OptionRect(slot, opt));
        await Move(at);
        Press(Key.Space);
        ClickNow(at);
        await Frames(1);
        Release(Key.Space);
        await Seconds(0.5);
        Info("H02", $"Space then option click in one frame on '{d.Title}' ({opt}): open {sim.State.Demands.Open.Any(x => x.Id == d.Id)}, speed {_main.Speed}, feed '{_main.Hud.Feed.Latest}'");
        await Tap(Key.Space);
        await Seconds(0.3);
        if (sim.State.Demands.Count > 0)
        {
            d = sim.State.Demands.Open[0];
            slot = _main.Hud.Rail.SlotOf(d.Id);
            opt = d.Options.First(o => o.Choosable && o.Cost <= sim.State.DivinePower).Id;
            at = Centre(_main.Hud.Rail.OptionRect(slot, opt));
            await Move(at);
            ClickNow(at);
            Press(Key.Space);
            await Frames(1);
            Release(Key.Space);
            await Seconds(0.5);
            Info("H03", $"option click then Space in one frame on '{d.Title}' ({opt}): open {sim.State.Demands.Open.Any(x => x.Id == d.Id)}, speed {_main.Speed}, feed '{_main.Hud.Feed.Latest}'");
            await Tap(Key.Space);
            Info("H03", $"after resume: card {d.Id} open {sim.State.Demands.Open.Any(x => x.Id == d.Id)}");
        }

        // H03b: an answer clicked while running, then Space in the same frame, then B while paused.
        await Turbo(() => sim.State.Demands.Open.Any(x => x.Options.Any(o => o.Choosable && o.Cost <= sim.State.DivinePower) && _main.Hud.Rail.SlotOf(x.Id) >= 0), 24);
        await Tap(Key.Key2);
        await Frames(3);
        // v0.2.1 re-check: the H03 answer may now resolve on resume and close a card, so wait for a suitable one again.
        await Turbo(() => sim.State.Demands.Open.Any(x => x.Options.Any(o => o.Choosable && o.Cost <= sim.State.DivinePower) && _main.Hud.Rail.SlotOf(x.Id) >= 0), 24);
        await Tap(Key.Key2);
        var q = sim.State.Demands.Open.First(x => x.Options.Any(o => o.Choosable && o.Cost <= sim.State.DivinePower) && _main.Hud.Rail.SlotOf(x.Id) >= 0);
        var qOpt = q.Options.First(o => o.Choosable && o.Cost <= sim.State.DivinePower).Id;
        var rejectedBefore = _rejected.Count;
        var qAt = Centre(_main.Hud.Rail.OptionRect(_main.Hud.Rail.SlotOf(q.Id), qOpt));
        await Move(qAt);
        ClickNow(qAt);
        Press(Key.Space);
        await Frames(1);
        Release(Key.Space);
        var pendingAfterPause = sim.State.PendingCommands.Count;
        await Tap(Key.B);
        await Seconds(0.3);
        var lost = _rejected.Skip(rejectedBefore).ToList();
        await Shot("H03b_answer_then_pause_then_bless");
        await Tap(Key.Space);
        await Seconds(1);
        Info("H03b", $"answered '{q.Title}' ({qOpt}) then paused in the same frame: pending {pendingAfterPause}; after B while paused rejected [{string.Join(" | ", lost)}]; after resume card open {sim.State.Demands.Open.Any(x => x.Id == q.Id)}");

        // Answer a card the instant it times out (an answer queued on the countdown's last tick should win).
        await Turbo(() => sim.State.Demands.Open.Any(x => _main.Hud.Rail.SlotOf(x.Id) >= 0 && x.Options.Any(o => o.Choosable && !o.IsDefault && o.Cost <= sim.State.DivinePower)), 24);
        await Tap(Key.Key1);
        var target = sim.State.Demands.Open.Where(x => _main.Hud.Rail.SlotOf(x.Id) >= 0 && x.Options.Any(o => o.Choosable && !o.IsDefault && o.Cost <= sim.State.DivinePower)).OrderBy(x => x.ExpiresTick).FirstOrDefault();
        if (target is not null)
        {
            _main.TurboTicksPerFrame = 1;
            while (sim.State.Demands.Open.Any(x => x.Id == target.Id) && sim.State.Tick < target.ExpiresTick - 1)
            {
                await Frames(1);
            }

            var timeoutsBefore = _timeouts;
            var answersBefore = _answers;
            var choosable = target.Options.First(o => o.Choosable && !o.IsDefault && o.Cost <= sim.State.DivinePower);
            var s2 = _main.Hud.Rail.SlotOf(target.Id);
            _main.TurboTicksPerFrame = 0;
            var tickAtClick = sim.State.Tick;
            if (s2 >= 0)
            {
                await Click(Centre(_main.Hud.Rail.OptionRect(s2, choosable.Id)));
            }

            _main.TurboTicksPerFrame = 1;
            await Frames(3);
            _main.TurboTicksPerFrame = 0;
            Info("H04", $"answer clicked at tick {tickAtClick} (slot {s2}) for a card expiring at {target.ExpiresTick}: answers +{_answers - answersBefore}, timeouts +{_timeouts - timeoutsBefore}");
        }
        else
        {
            Info("H04", "no card with an affordable non-default option on the rail");
        }

        // Mash keys: 600 presses of every bound key and some unbound ones, a few per frame.
        var keys = new[] { Key.Space, Key.Key1, Key.Key2, Key.Key3, Key.Key4, Key.Key5, Key.Key9, Key.B, Key.X, Key.I, Key.C, Key.L, Key.V, Key.Escape, Key.W, Key.A, Key.S, Key.D, Key.G, Key.T, Key.N, Key.Enter, Key.Tab, Key.F1, Key.Q };
        for (var i = 0; i < 600; i++)
        {
            var k = keys[rng.Next(keys.Length)];
            Press(k);
            Release(k);
            if (i % 3 == 0)
            {
                await Frames(1);
            }
        }

        await Seconds(0.5);
        Info("H05", $"mash: speed {_main.Speed}, run ended {sim.State.RunEnded}, population {sim.State.Population}, board {_main.Hud.Board.Expanded}");
        await Shot("H05_after_key_mash");
        if (_main.Speed == 0)
        {
            await Tap(Key.Space);
        }

        // Clicks outside the map: top bar, side panel, empty rail slot, window corners and beyond.
        var size = GetWindow().Size;
        foreach (var p in new[] { new Vector2(5, 5), new Vector2(size.X - 5, 300), new Vector2(size.X - 150, size.Y - 5), new Vector2(-50, -50), new Vector2(size.X + 40, size.Y + 40), new Vector2(640, size.Y - 2) })
        {
            await Click(p);
            await Click(p, MouseButton.Right);
        }

        Info("H06", $"clicks outside the map: run ended {sim.State.RunEnded}, selected {_main.Villagers.SelectedId?.ToString() ?? "none"}");

        // Reset while an answer is resolving (answer + two Reset clicks in the same frame).
        await Turbo(() => sim.State.Demands.Count > 0, 24);
        await Tap(Key.Key2);
        await Seconds(0.3);
        d = sim.State.Demands.Open.FirstOrDefault(x => _main.Hud.Rail.SlotOf(x.Id) >= 0) ?? sim.State.Demands.Open[0];
        slot = System.Math.Max(0, _main.Hud.Rail.SlotOf(d.Id));
        opt = (d.Options.FirstOrDefault(o => o.Choosable && o.Cost <= sim.State.DivinePower) ?? d.Options.First(o => o.Choosable)).Id;
        var reset = Centre(_main.Hud.PowerButtons.Last());
        ClickNow(Centre(_main.Hud.Rail.OptionRect(slot, opt)));
        ClickNow(reset);
        ClickNow(reset);
        await Frames(1);
        ClickNow(reset);
        ClickNow(reset);
        await Seconds(2.5);
        Info("H07", $"answer + Reset ×4 in two frames: ended {sim.State.RunEnded}, verdict {_main.IsShowingVerdict}, answers {_answers}, title '{_main.Verdict.Current?.Title}'");
        await Shot("H07_reset_while_answering");
        Check("H07", sim.State.RunEnded && _main.IsShowingVerdict, "Reset during an answer ends the run with a Verdict");

        // Reset again on the Verdict and right after the new world.
        _main.UseReset();
        await Frames(3);
        var button = FindButton(_main.Verdict, "Begin a new world");
        ClickNow(Centre(button!));
        ClickNow(Centre(button!));
        await Frames(1);
        ClickNow(reset);
        ClickNow(reset);
        await Seconds(2.5);
        sim = _main.Sim;
        Info("H08", $"double-click New world then Reset ×2 at once: seed {_main.Session.Seed}, ended {sim.State.RunEnded}, verdict {_main.IsShowingVerdict}, population {sim.State.Population}, tick {sim.State.Tick}");
        await Shot("H08_reset_right_after_new_world");
        if (_main.IsShowingVerdict)
        {
            ClickNow(Centre(FindButton(_main.Verdict, "Begin a new world")!));
            await Seconds(1);
            sim = _main.Sim;
        }

        // Ten new worlds in a row (reset spam) – leaks show up in the shutdown log.
        for (var i = 0; i < 10; i++)
        {
            await Turbo(() => sim.Clock.YearAt(sim.State.Tick) >= 2, 48);
            _main.UseReset();
            await Seconds(1.6);
            var b = FindButton(_main.Verdict, "Begin a new world");
            if (b is not null && _main.IsShowingVerdict)
            {
                await Click(Centre(b));
            }

            await Frames(5);
            sim = _main.Sim;
        }

        Info("H09", $"10 resets in a row: verdict {_main.IsShowingVerdict}, population {sim.State.Population}, fx bursts {_main.Fx.ActiveBursts}, particles {_main.Fx.ActiveParticles}, emotes {_main.Emotes.Active}");

    }

    private async Task HuntTail()
    {
        var sim = _main.Sim;

        // Pause mid-effect (P01): smite then pause 0.25 s later.
        await Turbo(() => sim.State.DivinePower >= 30 && sim.State.Population >= 4, 48);
        await Turbo(() => sim.State.Villagers.Any(x => x.Stage == Spg.Core.Model.LifeStage.Adult && _main.Villagers.IsDrawn(x.Id)), 1);
        await Tap(Key.Key2);
        var v = sim.State.Villagers.First(x => x.Stage == Spg.Core.Model.LifeStage.Adult && _main.Villagers.IsDrawn(x.Id));
        _main.SelectVillager(v.Id);
        await Seconds(1);
        await Tap(Key.X);
        await Seconds(0.25);
        await Tap(Key.Space);
        var bursts = _main.Fx.ActiveBursts;
        await Seconds(2);
        await Shot("P01_paused_mid_smite");
        Check("P01", _main.Fx.ActiveBursts == bursts && bursts > 0, $"paused mid-smite: bursts {bursts} -> {_main.Fx.ActiveBursts} after 2 s");
        await Tap(Key.Space);
        await Seconds(1.5);
        Info("P01b", $"resumed: bursts {_main.Fx.ActiveBursts}");

        // Lose focus / alt-tab equivalent: window minimise and restore mid-run.
        GetWindow().Mode = Window.ModeEnum.Minimized;
        await Seconds(1.5);
        GetWindow().Mode = Window.ModeEnum.Windowed;
        await Seconds(1);
        Info("H10", $"minimise/restore: window {GetWindow().Size}, map {_main.MapRect.Size}, speed {_main.Speed}");
        await Shot("H10_after_minimise_restore");

        // Max speed for a long stretch of real time (not turbo).
        await Tap(Key.Key4);
        await Seconds(60);
        Info("H11", $"60 s at 4×: year {sim.Clock.YearAt(sim.State.Tick)}, population {sim.State.Population}, chaos {sim.State.Chaos:0}, lost {sim.State.IsLost}, ended {sim.State.RunEnded}, FPS {Engine.GetFramesPerSecond()}, static mem {OS.GetStaticMemoryUsage() / 1048576} MB");
        await Shot("H11_after_60s_at_4x");
    }

    // ------------------------------------------------------------------ arrow keys, zoomed in

    private async Task Arrows()
    {
        // K08b redone zoomed in, so the camera is not clamped on the axis tested (at the default zoom the whole valley
        // width is visible and horizontal panning is clamped by design).
        var mid = _main.MapRect.GetCenter();
        await Wheel(mid, MouseButton.WheelUp);
        await Wheel(mid, MouseButton.WheelUp);
        await Seconds(0.5);
        var cam = _main.Camera.Position;
        await Hold(Key.Up, 0.6);
        var afterUp = _main.Camera.Position;
        await Hold(Key.Right, 0.6);
        var afterRight = _main.Camera.Position;
        await Hold(Key.Down, 0.6);
        var afterDown = _main.Camera.Position;
        await Hold(Key.Left, 0.6);
        Check("K08b", afterUp.Y < cam.Y && afterRight.X > afterUp.X && afterDown.Y > afterRight.Y && _main.Camera.Position.X < afterDown.X,
            $"zoom {_main.Camera.Zoom.X:0.###}: start {cam}, Up {afterUp}, Right {afterRight}, Down {afterDown}, Left {_main.Camera.Position}");
        await Shot("K08b_arrows_zoomed");
    }

    // ------------------------------------------------------------------ window sizes

    private async Task Sizes()
    {
        var sim = _main.Sim;
        await Turbo(() => sim.State.Demands.Count >= 3 || sim.Clock.YearAt(sim.State.Tick) >= 40, 24);
        await Tap(Key.Space);
        foreach (var size in new[] { new Vector2I(1280, 720), new Vector2I(1920, 1080), new Vector2I(1024, 600), new Vector2I(800, 600), new Vector2I(640, 360), new Vector2I(1600, 1200) })
        {
            GetWindow().Size = size;
            await Seconds(0.8);
            var rail = _main.Hud.Rail.RailRect;
            var map = _main.MapRect;
            var cut = Enumerable.Range(0, DemandRail.Slots).Where(i => _main.Hud.Rail.CardDemandId(i) >= 0 && !_main.Hud.Rail.CardShowsAllText(i)).ToList();
            Check($"R.{size.X}x{size.Y}", !rail.Intersects(map) && cut.Count == 0, $"window {GetWindow().Size}, visible {GetViewport().GetVisibleRect().Size}, map {map}, rail {rail}, overlap {rail.Intersects(map)}, cards with cut text [{string.Join(",", cut)}]");
            await Shot($"R_{size.X}x{size.Y}");
        }

        GetWindow().Size = new Vector2I(1280, 720);
        GetWindow().Mode = Window.ModeEnum.Maximized;
        await Seconds(1);
        Info("R04", $"maximised: {GetWindow().Size}");
        await Shot("R04_maximised");
        GetWindow().Mode = Window.ModeEnum.Windowed;
        await Seconds(0.5);
    }

    // ------------------------------------------------------------------ helpers

    private async Task<bool> AnswerFirstAffordable(string id)
    {
        var sim = _main.Sim;
        foreach (var d in sim.State.Demands.Open.ToList())
        {
            var option = d.Options.FirstOrDefault(o => o.Choosable && o.Cost <= sim.State.DivinePower);
            if (option is null)
            {
                continue;
            }

            var slot = _main.Hud.Rail.SlotOf(d.Id);
            var before = _answers;
            await Move(Centre(_main.Hud.Rail.OptionRect(slot, option.Id)));
            await Seconds(0.3);
            await Shot($"{id}_before_click");
            await Click(Centre(_main.Hud.Rail.OptionRect(slot, option.Id)));
            await Seconds(1);
            Check(id, _answers > before && !sim.State.Demands.Open.Any(x => x.Id == d.Id), $"clicked '{option.Label}' on '{d.Title}': answered {_answers > before}; feed '{_main.Hud.Feed.Latest}'");
            await Shot($"{id}_after_answer");
            return true;
        }

        Info(id, "no affordable option on the open cards");
        return false;
    }

    private int SlotWithFind()
    {
        for (var i = 0; i < DemandRail.Slots; i++)
        {
            if (_main.Hud.Rail.CardDemandId(i) >= 0 && _main.Hud.Rail.HasFind(i))
            {
                return i;
            }
        }

        return -1;
    }

    private void LogRail(string id)
    {
        for (var i = 0; i < DemandRail.Slots; i++)
        {
            if (_main.Hud.Rail.CardDemandId(i) >= 0)
            {
                Info(id, $"slot {i}: {Flat(_main.Hud.Rail.CardText(i), 200)} [{CardSeconds(i)}] all text shown {_main.Hud.Rail.CardShowsAllText(i)}");
            }
        }
    }

    private string CardSeconds(int slot) => slot < 0 ? "?" :
        string.Join("/", AllLabels(_main.Hud.Rail).Select(l => l.Text).Where(t => t.EndsWith(" s") || t == "paused"));

    private string TopBarText() => string.Join(" · ", AllLabels(_main.Hud.TopBar).Select(l => l.Text).Where(t => t.Length > 0));

    private static IEnumerable<Label> AllLabels(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is Label l && l.IsVisibleInTree())
            {
                yield return l;
            }

            foreach (var inner in AllLabels(child))
            {
                yield return inner;
            }
        }
    }

    private static Button? FindButton(Node node, string text)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is Button b && b.Text == text)
            {
                return b;
            }

            if (FindButton(child, text) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    private static Vector2 Centre(Control c) => c.GetGlobalRect().GetCenter();

    private static Vector2 Centre(Rect2 r) => r.GetCenter();

    private static string Flat(string s, int max)
    {
        var flat = s.Replace("\n", " / ");
        return flat.Length <= max ? flat : flat[..max] + "…";
    }

    private async Task Turbo(System.Func<bool> until, int ticksPerFrame = 48, int maxFrames = 4000)
    {
        _main.TurboTicksPerFrame = ticksPerFrame;
        for (var i = 0; i < maxFrames && !until() && !_main.Sim.State.RunEnded; i++)
        {
            await Frames(1);
        }

        _main.TurboTicksPerFrame = 0;
    }

    private async Task Until(System.Func<bool> until, double seconds)
    {
        var end = Time.GetTicksMsec() + (ulong)(seconds * 1000);
        while (!until() && Time.GetTicksMsec() < end)
        {
            await Frames(1);
        }
    }

    private async Task Frames(int n)
    {
        for (var i = 0; i < n; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private async Task Seconds(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);

    private static void Press(Key k) => Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = true });

    private static void Release(Key k) => Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = false });

    private async Task Tap(Key k)
    {
        Press(k);
        await Frames(1);
        Release(k);
        await Frames(2);
    }

    private async Task Hold(Key k, double seconds)
    {
        Press(k);
        await Seconds(seconds);
        Release(k);
        await Frames(2);
    }

    private static void MoveNow(Vector2 at) => Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });

    private async Task Move(Vector2 at)
    {
        MoveNow(at);
        await Frames(2);
    }

    private static void ClickNow(Vector2 at, MouseButton button = MouseButton.Left)
    {
        MoveNow(at);
        Input.ParseInputEvent(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = button, Pressed = true, ButtonMask = (MouseButtonMask)(1 << ((int)button - 1)) });
        Input.ParseInputEvent(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = button, Pressed = false });
    }

    private async Task Click(Vector2 at, MouseButton button = MouseButton.Left)
    {
        MoveNow(at);
        await Frames(1);
        Input.ParseInputEvent(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = button, Pressed = true, ButtonMask = (MouseButtonMask)(1 << ((int)button - 1)) });
        await Frames(1);
        Input.ParseInputEvent(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = button, Pressed = false });
        await Frames(2);
    }

    private async Task Wheel(Vector2 at, MouseButton wheel)
    {
        MoveNow(at);
        Input.ParseInputEvent(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = wheel, Pressed = true, Factor = 1 });
        Input.ParseInputEvent(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = wheel, Pressed = false, Factor = 1 });
        await Frames(2);
    }

    private async Task Drag(Vector2 from, Vector2 to, MouseButton button)
    {
        MoveNow(from);
        Input.ParseInputEvent(new InputEventMouseButton { Position = from, GlobalPosition = from, ButtonIndex = button, Pressed = true });
        await Frames(1);
        for (var i = 1; i <= 10; i++)
        {
            var p = from.Lerp(to, i / 10f);
            Input.ParseInputEvent(new InputEventMouseMotion { Position = p, GlobalPosition = p, Relative = (to - from) / 10f });
            await Frames(1);
        }

        Input.ParseInputEvent(new InputEventMouseButton { Position = to, GlobalPosition = to, ButtonIndex = button, Pressed = false });
        await Frames(2);
    }

    private async Task Shot(string name)
    {
        await Frames(2);
        var image = GetViewport().GetTexture().GetImage();
        var path = System.IO.Path.Combine(ProjectSettings.GlobalizePath(_dir), name + ".png");
        image.SavePng(path);
        Info("SHOT", $"{name}.png ({image.GetWidth()}x{image.GetHeight()})");
    }

    private void Check(string id, bool ok, string detail)
    {
        if (!ok)
        {
            _fails++;
        }

        Line($"{id} {(ok ? "PASS" : "FAIL")}: {detail}");
    }

    private void Fail(string id, string detail) => Check(id, false, detail);

    private void Info(string id, string detail) => Line($"{id} INFO: {detail}");

    private void Line(string text)
    {
        var line = $"[qa] {text}";
        _lines.Add(line);
        GD.Print(line);
    }
}
