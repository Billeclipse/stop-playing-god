using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Spg.Core.Events;

namespace StopPlayingGod.Tests;

/// <summary>
/// QA-only parts for the v0.2.1-preview re-check (qa/v0.2.1-preview): the repro steps of B04, B05, B06, B08 and B11
/// from qa/v0.2-preview/bugs.md, the playtest log on and off (with the launch's own flags, not forced), and the
/// careless-player hunt around the changed areas. Same rules as <see cref="QaRun"/>: synthetic input only, observes
/// and reports, never changes a rule.
/// </summary>
public sealed partial class QaRun
{
    private readonly List<int> _answeredIds = new();
    private readonly List<int> _timedOutIds = new();
    private readonly List<string> _inspireFeeds = new();

    private void SubscribeRecheck(GameSession session)
    {
        _answeredIds.Clear(); // demand ids restart in every new world
        _timedOutIds.Clear();
        session.On<DemandAnswered>(e => _answeredIds.Add(e.DemandId));
        session.On<DemandTimedOut>(e => _timedOutIds.Add(e.DemandId));
        session.On<InspirationGiven>(e => _inspireFeeds.Add($"touched {e.VillagersTouched}"));
    }

    // ------------------------------------------------------------------ B01–B11 repros

    private async Task Recheck()
    {
        var sim = _main.Sim;
        await Tap(Key.Key2);

        // B08: pause, rest the cursor on Bless, unpause with Space without moving the mouse.
        var bless = _main.Hud.PowerButtons.Reverse().Skip(3).First();
        await Tap(Key.Space);
        await Move(Centre(bless));
        await Seconds(1.6);
        var pausedTip = bless.TooltipText;
        await Shot("B08_paused_tooltip");
        await Tap(Key.Space);
        await Seconds(1.6);
        var runningTip = bless.TooltipText;
        await Shot("B08_after_unpause_no_mouse_move");
        Check("B08", pausedTip.Contains("Time stands still") && !runningTip.Contains("Time stands still") && _main.Speed > 0,
            $"paused tooltip '{Flat(pausedTip, 90)}' -> after Space (cursor not moved) '{Flat(runningTip, 90)}', speed {_main.Speed}");
        await Move(_main.MapRect.GetCenter());

        // B06 (a): Inspire with one villager in range – select a villager with nobody else within the inspire radius.
        var radius = sim.Config.DivinePower.InspireRadius;
        Spg.Core.Model.Villager? alone = null;
        await Turbo(() =>
        {
            if (sim.State.DivinePower < sim.Config.DivinePower.InspireCost + 1)
            {
                return false;
            }

            alone = sim.State.Villagers.FirstOrDefault(v => _main.Villagers.IsDrawn(v.Id) &&
                sim.State.Villagers.Count(o => Dist(o.Tile, v.Tile) <= radius + 1) == 1);
            return alone is not null;
        }, 2, 6000);
        if (alone is not null)
        {
            _main.SelectVillager(alone.Id);
            await Frames(2);
            var before = _inspireFeeds.Count;
            await Tap(Key.I);
            await Seconds(0.6);
            var feed = _main.Hud.Feed.Latest;
            Info("B06a", $"inspired around {alone.Name} (alone within {radius + 1} tiles): event [{string.Join(",", _inspireFeeds.Skip(before))}], feed '{feed}'");
            Check("B06a", !feed.Contains("1 villagers"), $"feed '{feed}'");
            await Shot("B06_inspire_one_villager");
        }
        else
        {
            Info("B06a", "no lone villager found in time");
        }

        // B05 + B06 (b): pause, THE RESET twice, read the stats line, click "Begin a new world".
        await Tap(Key.Escape);
        await Tap(Key.Space);
        var reset = _main.Hud.PowerButtons.Last();
        await Click(Centre(reset));
        await Seconds(0.4);
        await Click(Centre(reset));
        await Seconds(2.5);
        var stats = string.Join(" / ", AllLabels(_main.Verdict).Select(l => l.Text).Where(t => t.Contains("divine act") || t.Contains("law")));
        Info("B06b", $"verdict stats: {Flat(stats, 300)}");
        await Shot("B06_B05_verdict_from_paused");
        var button = FindButton(_main.Verdict, "Begin a new world");
        await Click(Centre(button!));
        await Seconds(1.5);
        sim = _main.Sim;
        var t0 = sim.State.Tick;
        await Seconds(1);
        await Shot("B05_new_world_after_paused_end");
        Check("B05", _main.Speed > 0 && sim.State.Tick > t0 && !_main.Hud.PowersHeld, $"new world: speed {_main.Speed}, tick {t0} -> {sim.State.Tick}, powers held {_main.Hud.PowersHeld}");

        // B06 (c): a run with exactly one divine act (one Bless), then THE RESET.
        await Turbo(() => sim.State.DivinePower >= 20, 24);
        await Tap(Key.Key2);
        _main.SelectVillager(sim.State.Villagers[0].Id);
        await Frames(2);
        await Tap(Key.B);
        await Seconds(0.6);
        _main.UseReset();
        await Frames(2);
        _main.UseReset();
        await Seconds(2.5);
        stats = string.Join(" / ", AllLabels(_main.Verdict).Select(l => l.Text).Where(t => t.Contains("divine act")));
        Check("B06c", stats.Contains("1 divine act") && !stats.Contains("1 divine acts"), $"one Bless then Reset: {Flat(stats, 300)}");
        await Shot("B06_verdict_one_divine_act");
        await Click(Centre(FindButton(_main.Verdict, "Begin a new world")!));
        await Seconds(1);
        sim = _main.Sim;

        // B04: an answer given while running, Space before the next tick, then something else while paused, unpause.
        foreach (var variant in new[] { "bless", "law", "other-option", "nothing" })
        {
            await AnswerThenPause(variant);
            sim = _main.Sim;
        }

        // B07: three cards – log the slots (the doc now says a card keeps its slot).
        await Turbo(() => sim.State.Demands.Count >= 3 || sim.State.IsLost, 24, 6000);
        await Tap(Key.Key2);
        await Seconds(0.5);
        LogRail("B07");
        await Shot("B07_three_cards");

        // B11: resize below 1280×720.
        foreach (var size in new[] { new Vector2I(800, 600), new Vector2I(640, 360), new Vector2I(1024, 600), new Vector2I(1279, 719) })
        {
            GetWindow().Size = size;
            DisplayServer.WindowSetSize(size);
            await Seconds(0.8);
            var got = GetWindow().Size;
            Check($"B11.{size.X}x{size.Y}", got.X >= 1280 && got.Y >= 720, $"asked {size}, window {got}, min {GetWindow().MinSize}, visible {GetViewport().GetVisibleRect().Size}");
            await Shot($"B11_asked_{size.X}x{size.Y}");
        }

        GetWindow().Size = new Vector2I(1280, 720);
        await Seconds(0.5);
    }

    private async Task AnswerThenPause(string variant)
    {
        var sim = _main.Sim;
        bool Ready(Spg.Core.Model.Demand x) =>
            _main.Hud.Rail.SlotOf(x.Id) >= 0 && x.Options.Any(o => o.Choosable && o.Cost <= sim.State.DivinePower) &&
            x.ExpiresTick - sim.State.Tick > 30;
        var needOther = variant == "other-option";
        await Turbo(() => sim.State.Demands.Open.Count(Ready) >= (needOther ? 2 : 1), 24, 8000);
        await Tap(Key.Key2);
        await Frames(3);
        var cards = sim.State.Demands.Open.Where(Ready).ToList();
        if (cards.Count < (needOther ? 2 : 1))
        {
            Info($"B04.{variant}", "no suitable card came up");
            return;
        }

        var q = cards[0];
        var qOpt = q.Options.First(o => o.Choosable && o.Cost <= sim.State.DivinePower).Id;
        var answersBefore = _answeredIds.Count(id => id == q.Id);
        var rejectedBefore = _rejected.Count;
        var at = Centre(_main.Hud.Rail.OptionRect(_main.Hud.Rail.SlotOf(q.Id), qOpt));
        await Move(at);
        var tickAtClick = sim.State.Tick;
        ClickNow(at);
        Press(Key.Space);
        await Frames(1);
        Release(Key.Space);
        await Frames(2);
        var tickAtPause = sim.State.Tick;
        var pending = sim.State.PendingCommands.Count;
        switch (variant)
        {
            case "bless":
                _main.SelectVillager(sim.State.Villagers[0].Id);
                await Frames(1);
                await Tap(Key.B);
                break;
            case "law":
                await Click(Centre(_main.Hud.PowerButtons.First()));
                break;
            case "other-option":
                var o = cards[1];
                var oOpt = o.Options.First(x => x.Choosable).Id;
                await Click(Centre(_main.Hud.Rail.OptionRect(_main.Hud.Rail.SlotOf(o.Id), oOpt)));
                break;
        }

        await Seconds(0.5);
        var openWhilePaused = sim.State.Demands.Open.Any(x => x.Id == q.Id);
        await Shot($"B04_{variant}_paused");
        await Tap(Key.Space);
        await Seconds(1.2);
        var answered = _answeredIds.Count(id => id == q.Id) - answersBefore;
        var closed = !sim.State.Demands.Open.Any(x => x.Id == q.Id);
        var rejected = _rejected.Skip(rejectedBefore).ToList();
        Check($"B04.{variant}", answered == 1 && closed && !_timedOutIds.Contains(q.Id),
            $"'{q.Title}' option {qOpt} clicked at tick {tickAtClick}, paused at {tickAtPause} (pending {pending}); while paused: {variant}, card open {openWhilePaused}; " +
            $"after resume answered x{answered}, closed {closed}, timed out {_timedOutIds.Contains(q.Id)}; rejected [{string.Join(" | ", rejected)}]; feed '{_main.Hud.Feed.Latest}'");
        if (variant == "law" && sim.State.ActiveLaws.Count > 0)
        {
            await Click(Centre(_main.Hud.PowerButtons.First()));
            await Seconds(0.3);
        }
    }

    private async Task TooltipFlips()
    {
        // B08 follow-up: what a resting cursor shows across pause flips, running first.
        await Tap(Key.Key2);
        var bless = _main.Hud.PowerButtons.Reverse().Skip(3).First();
        await Move(Centre(bless));
        await Seconds(1.6);
        await Shot("B08b_1_running_hover");
        for (var i = 2; i <= 4; i++)
        {
            await Tap(Key.Space);
            await Seconds(1.6);
            await Shot($"B08b_{i}_{(_main.Speed == 0 ? "paused" : "running")}_after_space");
            Info("B08b", $"flip {i - 1}: speed {_main.Speed}, TooltipText '{Flat(bless.TooltipText, 60)}'");
        }

        MoveNow(Centre(bless) + new Vector2(3, 0));
        await Seconds(1.6);
        await Shot("B08b_5_after_mouse_nudge");
    }

    // ------------------------------------------------------------------ playtest log, the launch's own flags

    private async Task LogPart()
    {
        var sim = _main.Sim;
        var on = _main.Playtest.Enabled;
        Info("LOG", $"playtest log enabled {on}, REC visible {_main.Hud.RecLabel.Visible}, args [{string.Join(" ", OS.GetCmdlineArgs())}] [{string.Join(" ", OS.GetCmdlineUserArgs())}]");
        await Tap(Key.Key2);
        await Seconds(1);
        await Shot(on ? "U05_log_on_first_frame" : "U01_log_off_first_frame");
        foreach (var k in new[] { Key.G, Key.T, Key.N })
        {
            await Tap(k);
            Info("LOG.marker", $"{k}: feed '{_main.Hud.Feed.Latest}'");
        }

        // A marker while paused (documented to work while paused).
        await Tap(Key.Space);
        await Tap(Key.G);
        Info("LOG.marker.paused", $"G while paused: feed '{_main.Hud.Feed.Latest}'");
        await Tap(Key.Space);

        // One answered card and one time-out, then THE RESET.
        await Turbo(() => sim.State.Demands.Count > 0, 24, 6000);
        await Tap(Key.Key2);
        await Seconds(0.5);
        await AnswerFirstAffordable(on ? "U05_answer" : "U01_answer");
        var before = _timeouts;
        await Tap(Key.Key4);
        await Turbo(() => _timeouts > before, 2, 6000);
        await Tap(Key.Key2);
        await Shot(on ? "U05_running_with_rec" : "U01_running_no_rec");
        _main.UseReset();
        await Frames(2);
        _main.UseReset();
        await Seconds(3);
        var panel = _main.Playtest.EndPanel;
        Check(on ? "U05" : "U01", panel.Showing == on && _main.Hud.RecLabel.Visible == on && (_main.Playtest.LastJsonPath is not null) == on,
            $"log {on}: REC visible {_main.Hud.RecLabel.Visible}, questions panel {panel.Showing}, last log {_main.Playtest.LastJsonPath ?? "none"}");
        await Shot(on ? "U05_verdict_with_questions" : "U01_verdict_no_questions");
        if (on)
        {
            panel.Choose(4, 3, 2, "qa note");
            panel.Save();
            await Seconds(0.5);
            Info("U05.answers", $"answers saved for {_main.Playtest.LastJsonPath}");
        }

        await Click(Centre(FindButton(_main.Verdict, "Begin a new world")!));
        await Seconds(1.5);
        Info("LOG.run2", $"second run: REC {_main.Hud.RecLabel.Visible}, questions {panel.Showing}");
        await Seconds(2);
    }

    // ------------------------------------------------------------------ careless player around the changes

    private async Task Hunt3()
    {
        var sim = _main.Sim;
        var reset = Centre(_main.Hud.PowerButtons.Last());

        // H21: pause flips with the cursor resting on a card option and on Bless – tooltips follow each flip.
        await Turbo(() => sim.State.Demands.Count > 0, 24, 6000);
        await Tap(Key.Key2);
        var d = sim.State.Demands.Open[0];
        var slot = _main.Hud.Rail.SlotOf(d.Id);
        var opt = d.Options.First(o => o.Choosable).Id;
        await Move(Centre(_main.Hud.Rail.OptionRect(slot, opt)));
        await Seconds(1.6);
        for (var i = 0; i < 7; i++)
        {
            await Tap(Key.Space);
            await Seconds(0.25);
        }

        await Seconds(1.2);
        await Shot("H21_card_tooltip_after_7_flips_paused");
        Info("H21", $"7 pause flips over a card option: speed {_main.Speed}, card '{d.Title}' open {sim.State.Demands.Open.Any(x => x.Id == d.Id)}");
        await Tap(Key.Space);
        await Seconds(1.2);
        await Shot("H21_card_tooltip_after_8th_flip_running");

        // H22: answer, pause and THE RESET ×2 inside two frames.
        await Turbo(() => sim.State.Demands.Open.Any(x => _main.Hud.Rail.SlotOf(x.Id) >= 0 && x.Options.Any(o => o.Choosable && o.Cost <= sim.State.DivinePower)), 24, 6000);
        await Tap(Key.Key2);
        await Frames(2);
        d = sim.State.Demands.Open.First(x => _main.Hud.Rail.SlotOf(x.Id) >= 0 && x.Options.Any(o => o.Choosable && o.Cost <= sim.State.DivinePower));
        opt = d.Options.First(o => o.Choosable && o.Cost <= sim.State.DivinePower).Id;
        ClickNow(Centre(_main.Hud.Rail.OptionRect(_main.Hud.Rail.SlotOf(d.Id), opt)));
        Press(Key.Space);
        await Frames(1);
        Release(Key.Space);
        ClickNow(reset);
        ClickNow(reset);
        await Seconds(2.5);
        Info("H22", $"answer + pause + Reset×2: ended {sim.State.RunEnded}, verdict {_main.IsShowingVerdict}, answered '{d.Title}' {_answeredIds.Contains(d.Id)}, title '{_main.Verdict.Current?.Title}'");
        await Shot("H22_answer_pause_reset");
        Check("H22", sim.State.RunEnded && _main.IsShowingVerdict, "one clean Verdict");

        // H23: new world after a run ended paused at 4× – the new world should run (and at what speed).
        await Click(Centre(FindButton(_main.Verdict, "Begin a new world")!));
        await Seconds(1);
        sim = _main.Sim;
        await Tap(Key.Key4);
        await Tap(Key.Space);
        _main.UseReset();
        await Frames(1);
        _main.UseReset();
        await Seconds(2.5);
        await Click(Centre(FindButton(_main.Verdict, "Begin a new world")!));
        await Seconds(1);
        sim = _main.Sim;
        Info("H23", $"new world after a 4× run ended paused: speed {_main.Speed}, powers held {_main.Hud.PowersHeld}");
        await Shot("H23_new_world_after_4x_paused");
        Check("H23", _main.Speed > 0, $"speed {_main.Speed}");

        // H24: Space pressed on the same frame as "Begin a new world", and right after it.
        await Tap(Key.Key2);
        _main.UseReset();
        await Frames(1);
        _main.UseReset();
        await Seconds(2.5);
        var button = FindButton(_main.Verdict, "Begin a new world")!;
        ClickNow(Centre(button));
        Press(Key.Space);
        await Frames(1);
        Release(Key.Space);
        await Seconds(1);
        sim = _main.Sim;
        Info("H24", $"New world + Space same frame: verdict {_main.IsShowingVerdict}, speed {_main.Speed}, powers held {_main.Hud.PowersHeld}, tick {sim.State.Tick}");
        await Shot("H24_new_world_plus_space");
        if (_main.Speed == 0)
        {
            await Tap(Key.Space);
        }

        // H25: pause/answer mashing – 40 rounds of click-option / Space at random, then unpause and let it settle.
        var rng = new System.Random(11);
        await Turbo(() => sim.State.Demands.Count >= 2, 24, 6000);
        await Tap(Key.Key4);
        for (var i = 0; i < 40; i++)
        {
            var open = sim.State.Demands.Open.Where(x => _main.Hud.Rail.SlotOf(x.Id) >= 0).ToList();
            if (open.Count > 0 && rng.Next(2) == 0)
            {
                var c = open[rng.Next(open.Count)];
                var shown = c.Options.Where(x => x.Choosable).ToList();
                var o = shown[rng.Next(shown.Count)];
                ClickNow(Centre(_main.Hud.Rail.OptionRect(_main.Hud.Rail.SlotOf(c.Id), o.Id)));
            }
            else
            {
                Press(Key.Space);
                Release(Key.Space);
            }

            await Frames(rng.Next(1, 4));
        }

        if (_main.Speed == 0)
        {
            await Tap(Key.Space);
        }

        await Seconds(2);
        var dup = _answeredIds.GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        var both = _answeredIds.Intersect(_timedOutIds).ToList();
        Check("H25", dup.Count == 0 && both.Count == 0, $"after mashing: answered {_answeredIds.Count}, timed out {_timedOutIds.Count}, answered twice [{string.Join(",", dup)}], answered and timed out [{string.Join(",", both)}], rejected {_rejected.Count}, speed {_main.Speed}");
        await Shot("H25_after_pause_answer_mash");

        // H26: resize while paused, below the minimum, then maximise and back.
        await Tap(Key.Space);
        DisplayServer.WindowSetSize(new Vector2I(600, 300));
        await Seconds(0.6);
        Info("H26", $"paused, asked 600x300: window {GetWindow().Size}");
        GetWindow().Mode = Window.ModeEnum.Maximized;
        await Seconds(0.8);
        GetWindow().Mode = Window.ModeEnum.Windowed;
        await Seconds(0.8);
        Info("H26", $"after maximise/restore: window {GetWindow().Size}, map {_main.MapRect.Size}");
        await Shot("H26_after_resize_paused");
        await Tap(Key.Space);
        await Seconds(1);
    }

    private static int Dist(Spg.Core.Model.TilePos a, Spg.Core.Model.TilePos b) =>
        System.Math.Max(System.Math.Abs(a.X - b.X), System.Math.Abs(a.Y - b.Y));
}
