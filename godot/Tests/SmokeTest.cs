using Godot;
using Spg.Core.Judgment;
using Spg.Core.Model;
using Spg.Core.Runs;

namespace StopPlayingGod.Tests;

/// <summary>
/// Headless end-to-end check: loads the main scene, fast-forwards a few in-game years, uses Bless, Smite and
/// Reset through the same methods the HUD calls, waits for the Verdict screen, starts a new world, then exits
/// 0 ("SMOKE TEST PASSED") or 1 with the reason.
/// </summary>
public sealed partial class SmokeTest : Node
{
    private const int TimeoutFrames = 550;
    private const int Years = 4;

    /// <summary>Ticks per frame while waiting for the first prayer (they start after year 12).</summary>
    private const int PrayerTurbo = 50;

    private Main _main = null!;
    private Phase _phase = Phase.Growing;
    private int _frame;
    private int _keyStep;
    private double _expectedSpeed = double.NaN;
    private int? _boardPick;
    private Vector2? _boardPickAt;
    private int _boardPickFrame;
    private bool _legendWasExpanded;
    private int _prayerFrame;
    private int _grantedPrayer;
    private double _speedBeforeLongPrayers;
    private readonly List<Petition> _longPrayers = new();

    private enum Phase
    {
        Growing,
        CheckingKeys,
        WaitingForBoard,
        CheckingBoardPick,
        CheckingBoardWithLegend,
        WaitingForPowers,
        WaitingForPrayer,
        CheckingPrayer,
        WaitingForGrant,
        CheckingLongPrayers,
        WaitingForVerdict,
        Done,
    }

    public override void _Ready()
    {
        // The real canvas: headless ignores --resolution and reports a square window, which would hide layout bugs.
        GetWindow().Size = new Vector2I(1280, 720);
        var scene = GD.Load<PackedScene>("res://Scenes/Main.tscn");
        if (scene?.Instantiate() is not Main main)
        {
            Fail("could not instantiate Main.tscn as Main");
            return;
        }

        _main = main;
        _main.FixedSeed = 42;
        _main.TurboTicksPerFrame = 200;
        _main.FxTimeScale = 0.05f;
        AddChild(_main);
    }

    public override void _Process(double delta)
    {
        if (_phase == Phase.Done)
        {
            return;
        }

        _frame++;
        try
        {
            Step();
        }
        catch (Exception ex)
        {
            Fail(ex.ToString());
            return;
        }

        if (_phase != Phase.Done && _frame > TimeoutFrames)
        {
            Fail($"timed out in phase {_phase} (tick {_main.Sim.State.Tick}, population {_main.Sim.State.Population})");
        }
    }

    private void Step()
    {
        var sim = _main.Sim;
        switch (_phase)
        {
            case Phase.Growing:
                if (sim.Clock.YearAt(sim.State.Tick) < Years)
                {
                    return;
                }

                _main.TurboTicksPerFrame = 1;
                CheckTopBarFits();
                Print($"after {Years} years: population {sim.State.Population}, food {sim.State.Food:0}, power {sim.State.DivinePower:0}, chaos {sim.State.Chaos:0}");
                _keyStep = 0;
                _phase = Phase.CheckingKeys;
                break;

            case Phase.CheckingKeys:
                if (!StepKeyCheck())
                {
                    return;
                }

                Press(KeyBindings.Board);
                _phase = Phase.WaitingForBoard;
                break;

            case Phase.WaitingForBoard:
                var board = _main.Hud.Board;
                if (!board.Expanded || board.TopRowId is not { } top)
                {
                    return;
                }

                // The row's click handler (what a real left click calls); simulated mouse events don't reach the GUI
                // headless. A real click on a row is a manual playtest check (docs/progress.md).
                _boardPick = top;
                _boardPickAt = _main.Villagers.PositionOf(top);
                board.ActivateTopRow();
                _boardPickFrame = _frame;
                _phase = Phase.CheckingBoardPick;
                break;

            case Phase.CheckingBoardPick:
                if (_frame == _boardPickFrame + 1)
                {
                    return; // the HUD refreshes the inspector on the next frame
                }

                CheckBoardPick(sim, _boardPick!.Value);
                CheckBoardFits();

                // The legend below can be open or closed; the board must make room either way.
                _legendWasExpanded = _main.Hud.LegendExpanded;
                _main.Hud.ToggleLegend();
                _boardPickFrame = _frame;
                _phase = Phase.CheckingBoardWithLegend;
                break;

            case Phase.CheckingBoardWithLegend:
                if (_frame < _boardPickFrame + 2)
                {
                    return;
                }

                CheckBoardFits();
                _main.Hud.ToggleLegend();
                if (_main.Hud.LegendExpanded != _legendWasExpanded)
                {
                    throw new InvalidOperationException("legend did not toggle back");
                }

                Print($"key {KeyBindings.Name(KeyBindings.Board)} opened the villager board ({_main.Hud.Board.RowCount} rows); its top row selected villager {_boardPick}, the inspector shows them and the camera heads to them");
                var target = sim.State.Villagers[^1];
                _main.Villagers.Select(target.Id);

                // Through the real input path: the keys the UI hints at must do what they say.
                Press(KeyBindings.Bless);
                Press(KeyBindings.Smite);
                _phase = Phase.WaitingForPowers;
                break;

            case Phase.WaitingForPowers:
                var log = sim.State.Log;
                if (log.Count(TownActionKinds.Bless) < 1 || log.Count(TownActionKinds.Smite) < 1)
                {
                    return;
                }

                Print($"keys {KeyBindings.Name(KeyBindings.Bless)} and {KeyBindings.Name(KeyBindings.Smite)} applied Bless and Smite; waiting for a prayer");
                _main.TurboTicksPerFrame = PrayerTurbo;
                _phase = Phase.WaitingForPrayer;
                break;

            case Phase.WaitingForPrayer:
                if (sim.State.Demands.All<Petition>().Count == 0)
                {
                    return;
                }

                _main.TurboTicksPerFrame = 1;
                _prayerFrame = _frame;
                _phase = Phase.CheckingPrayer;
                break;

            case Phase.CheckingPrayer:
                // Two frames for the HUD to bind and lay out the card.
                if (_frame < _prayerFrame + 2)
                {
                    return;
                }

                if (sim.State.Demands.All<Petition>().Count == 0)
                {
                    _main.TurboTicksPerFrame = PrayerTurbo;
                    _phase = Phase.WaitingForPrayer;
                    return;
                }

                if (!_main.Hud.Prayers.CanGrant(0))
                {
                    return;
                }

                CheckPrayerCard(sim);
                CheckFindAndLight(sim);
                _grantedPrayer = _main.Hud.Prayers.CardPetitionId(0);
                _main.Hud.Prayers.PressGrant(0);
                _phase = Phase.WaitingForGrant;
                break;

            case Phase.WaitingForGrant:
                if (!sim.State.Log.OfKind(TownActionKinds.Petition).Any(r => r.HasTag(TownActionKinds.GrantedTag)))
                {
                    return;
                }

                if (sim.State.Demands.All<Petition>().Any(p => p.Id == _grantedPrayer))
                {
                    throw new InvalidOperationException("the granted prayer is still open");
                }

                // The card leaves with the next HUD refresh.
                if (_main.Hud.Prayers.VisibleCards != sim.State.Demands.All<Petition>().Count)
                {
                    return;
                }

                Print($"Grant on the card answered prayer {_grantedPrayer}; {_main.Hud.Prayers.VisibleCards} card(s) left");
                ShowLongestPrayers(sim);
                _prayerFrame = _frame;
                _phase = Phase.CheckingLongPrayers;
                break;

            case Phase.CheckingLongPrayers:
                // Three frames for the HUD to bind the cards and settle their height.
                if (_frame < _prayerFrame + 3)
                {
                    return;
                }

                CheckPrayerCard(sim);
                var cards = _main.Hud.Prayers;
                Print($"{cards.VisibleCards} card(s) with the longest texts fit and show every word: \"{cards.CardTitle(0)}\" ({cards.CardRect(0).Size.X:0}×{cards.CardRect(0).Size.Y:0} px each, lowest edge at y {cards.CardRect(cards.VisibleCards - 1).End.Y:0}); issuing THE RESET");
                sim.State.Demands.Open.RemoveAll(d => d is Petition p && _longPrayers.Contains(p));
                _main.SetSpeed(_speedBeforeLongPrayers);
                _main.TurboTicksPerFrame = 1;
                _main.UseReset();
                _phase = Phase.WaitingForVerdict;
                break;

            case Phase.WaitingForVerdict:
                if (!_main.IsShowingVerdict)
                {
                    return;
                }

                var verdict = _main.Verdict.Current ?? throw new InvalidOperationException("Verdict screen has no verdict");
                if (sim.State.Population != 0 || !sim.State.RunEnded)
                {
                    throw new InvalidOperationException("Reset did not wipe the town");
                }

                if (verdict.Reasons.Count < 3)
                {
                    throw new InvalidOperationException($"Only {verdict.Reasons.Count} reasons");
                }

                Print($"verdict: {verdict.Outcome} – {verdict.Title}");
                foreach (var reason in verdict.Reasons)
                {
                    Print("  - " + reason);
                }

                _main.StartNewRun(43);
                if (_main.Sim.State.Population != 2 || _main.IsShowingVerdict)
                {
                    throw new InvalidOperationException("New world did not start cleanly");
                }

                _phase = Phase.Done;
                GD.Print("SMOKE TEST PASSED");
                GetTree().Quit(0);
                break;
        }
    }

    /// <summary>
    /// A raised prayer shows as a card that says what Core says, sits inside the map area of the 1280×720 canvas and
    /// stays clear of the top bar, the side panel and the open villager board.
    /// </summary>
    private void CheckPrayerCard(Spg.Core.Simulation sim)
    {
        var prayers = _main.Hud.Prayers;
        var open = sim.State.Demands.All<Petition>();
        if (prayers.VisibleCards != open.Count)
        {
            throw new InvalidOperationException($"{open.Count} open prayers but {prayers.VisibleCards} cards");
        }

        if (prayers.CardPetitionId(0) != open[0].Id || prayers.CardTitle(0) != open[0].Title)
        {
            throw new InvalidOperationException($"card shows '{prayers.CardTitle(0)}', Core says '{open[0].Title}'");
        }

        var view = GetViewport().GetVisibleRect().Size;
        var board = _main.Hud.Board.GetGlobalRect();
        for (var i = 0; i < prayers.VisibleCards; i++)
        {
            var rect = prayers.CardRect(i);
            if (rect.Position.X < 0 || rect.Position.Y < Hud.TopBarHeight || rect.End.X > view.X - Hud.SidePanelWidth || rect.End.Y > view.Y || rect.Size.X > PetitionPanel.CardWidth + 1)
            {
                throw new InvalidOperationException($"prayer card {i} at {rect} leaves the map area of a {view.X:0}×{view.Y:0} canvas");
            }

            if (rect.Intersects(board))
            {
                throw new InvalidOperationException($"prayer card {i} at {rect} covers the villager board at {board}");
            }

            if (!prayers.CardShowsAllText(i))
            {
                throw new InvalidOperationException($"prayer card {i} cuts off its text: \"{open[i].Title}\" / \"{open[i].Speech}\" / \"{open[i].Detail}\"");
            }

            // The card lies over houses: only its two buttons may keep the mouse from the map.
            var body = rect.Position + new Vector2(rect.Size.X / 2, 10);
            if (_main.Hud.IsOverOverlay(body))
            {
                throw new InvalidOperationException($"prayer card {i} keeps the mouse from the map at {body} (its text, not a button)");
            }

            foreach (var (name, button) in new[] { ("Grant", prayers.GrantRect(i)), ("Find", prayers.FindRect(i)) })
            {
                if (!rect.Encloses(button) || button.Size.X < 20 || button.Size.Y < 16)
                {
                    throw new InvalidOperationException($"the {name} button of prayer card {i} at {button} is not a usable button inside the card at {rect}");
                }

                if (!_main.Hud.IsOverOverlay(button.GetCenter()))
                {
                    throw new InvalidOperationException($"a click on the {name} button of prayer card {i} would also go to the map");
                }
            }
        }

        var first = prayers.CardRect(0);
        Print($"prayer card fits: \"{open[0].Title}\" – {open[0].Detail} ({first.Size.X:0}×{first.Size.Y:0} px at ({first.Position.X:0}, {first.Position.Y:0})), year {sim.Clock.YearAt(sim.State.Tick) + 1}, population {sim.State.Population}");
    }

    /// <summary>
    /// Find on the card selects the one who prays, exactly like a click on them; a light stands over that villager,
    /// and it keeps a readable size on screen even with the camera pulled back as far as it goes.
    /// </summary>
    private void CheckFindAndLight(Spg.Core.Simulation sim)
    {
        var petitioner = sim.State.Demands.All<Petition>()[0].VillagerId;
        _main.Villagers.Select(null);
        _main.Hud.Prayers.PressFind(0);
        if (_main.Villagers.SelectedId != petitioner)
        {
            throw new InvalidOperationException($"Find selected {_main.Villagers.SelectedId?.ToString() ?? "nobody"}, the prayer is villager {petitioner}'s");
        }

        var lights = _main.PrayerLights;
        if (!_main.Villagers.IsPraying(petitioner) || lights.Count != sim.State.Demands.All<Petition>().Count)
        {
            throw new InvalidOperationException($"villager {petitioner} prays but there {(lights.Count == 1 ? "is 1 light" : $"are {lights.Count} lights")} for {sim.State.Demands.All<Petition>().Count} open prayer(s)");
        }

        // The lamp stands right over the petitioner: within a few radii of where they are on screen.
        var map = new Rect2(0, Hud.TopBarHeight, GetViewport().GetVisibleRect().Size.X - Hud.SidePanelWidth, GetViewport().GetVisibleRect().Size.Y - Hud.TopBarHeight);
        var lamp = lights.LampAt(0);
        var feet = _main.Villagers.PositionOf(petitioner) ?? throw new InvalidOperationException("the petitioner is not on the map");
        var feetOnScreen = map.Position + (_main.Camera.GetCanvasTransform() * feet);
        var zoom = _main.Camera.Zoom.X;
        var reach = (Main.TileSize * zoom) + (lights.CurrentRadius * 3);
        if (lamp.DistanceTo(feetOnScreen) > reach || lamp.Y > feetOnScreen.Y)
        {
            throw new InvalidOperationException($"the prayer light is at {lamp}, the petitioner at {feetOnScreen} (zoom {zoom:0.00})");
        }

        var farthest = PrayerLights.Radius(Main.TileSize, CameraRig.MinZoom);
        if (farthest < PrayerLights.MinRadiusPixels || lights.CurrentRadius < PrayerLights.MinRadiusPixels)
        {
            throw new InvalidOperationException($"the prayer light is {lights.CurrentRadius:0.0} px here and {farthest:0.0} px fully zoomed out (minimum {PrayerLights.MinRadiusPixels:0})");
        }

        Print($"Find selects the petitioner; their light is {lights.CurrentRadius:0.0} px in radius at zoom {zoom:0.00} and {farthest:0.0} px fully zoomed out ({CameraRig.MinZoom:0.00})");
    }

    /// <summary>
    /// Fills every card with the longest texts the config can produce (the longest law name, the longest speech, the
    /// longest villager name in town) while time stands still, so the layout is checked at its worst, not only for
    /// whichever prayer the seed happens to raise first. The prayers are put straight into the state – nothing ticks
    /// while they are there – and taken out again before THE RESET.
    /// </summary>
    private void ShowLongestPrayers(Spg.Core.Simulation sim)
    {
        _speedBeforeLongPrayers = _main.Speed;
        _main.TurboTicksPerFrame = 0;
        _main.SetSpeed(0);
        sim.State.Demands.Open.Clear();

        var law = sim.Config.Laws.Definitions.OrderByDescending(d => d.Name.Length).First();
        var who = sim.State.Villagers.OrderByDescending(v => v.FullName.Length).First();
        var repeal = sim.Config.Demands.Prayer.Repeal;
        string Fill(string template) => ReasonText.Format(template, ("name", who.FullName), ("law", law.Name), ("hunger", 100), ("happiness", 100), ("residents", 10), ("capacity", 10));
        foreach (var texts in new[] { repeal.Whim, repeal.Need })
        {
            if (_longPrayers.Count == sim.Config.Demands.MaxOpen)
            {
                break;
            }

            _longPrayers.Add(new Petition
            {
                Id = 9000 + _longPrayers.Count,
                Kind = PetitionKind.Repeal,
                VillagerId = who.Id,
                Law = law.Id,
                RaisedTick = sim.State.Tick,
                ExpiresTick = sim.State.Tick + 100,
                Title = Fill(repeal.Title),
                Speech = Fill(texts.Speech.OrderByDescending(s => s.Length).First()),
                Detail = Fill(texts.Detail),
                Options =
                [
                    new DemandOption(Petition.GrantOption, sim.Config.Demands.Prayer.GrantLabel, 0, IsDefault: false, Choosable: true),
                    new DemandOption(Petition.UnansweredOption, string.Empty, 0, IsDefault: true, Choosable: false),
                ],
            });
        }

        sim.State.Demands.Open.AddRange(_longPrayers);
    }

    /// <summary>The top bar must fit the base 1280×720 viewport (1920×1080 scales the same layout up).</summary>
    private void CheckTopBarFits()
    {
        const float baseWidth = 1280;
        var viewport = GetViewport().GetVisibleRect().Size.X;
        var bar = _main.Hud.TopBar;
        var minimum = bar.GetCombinedMinimumSize().X;
        if (minimum > baseWidth || minimum > viewport)
        {
            throw new InvalidOperationException($"top bar needs {minimum:0} px but the viewport is {viewport:0} px (base {baseWidth:0})");
        }

        if (bar.GetGlobalRect().End.X > viewport + 0.5f)
        {
            throw new InvalidOperationException($"top bar ends at {bar.GetGlobalRect().End.X:0} px, past the {viewport:0} px viewport");
        }

        Print($"top bar fits: minimum width {minimum:0} px of {viewport:0} px");
    }

    private static void Print(string text) => GD.Print("[smoke] " + text);

    /// <summary>The open board must fit the 1280×720 canvas: inside the screen, left of the side panel, above the legend.</summary>
    private void CheckBoardFits()
    {
        var screen = GetViewport().GetVisibleRect().Size;
        var board = _main.Hud.Board.GetGlobalRect();
        var legend = _main.Hud.LegendRect;
        if (board.End.Y > screen.Y + 0.5f || board.End.X > screen.X - Hud.SidePanelWidth || board.Position.Y < Hud.TopBarHeight)
        {
            throw new InvalidOperationException($"villager board {board} does not fit the {screen} canvas beside the side panel");
        }

        if (board.Intersects(legend))
        {
            throw new InvalidOperationException($"villager board {board} overlaps the legend {legend}");
        }

        Print($"villager board fits: {board.Size.X:0}×{board.Size.Y:0} px at ({board.Position.X:0}, {board.Position.Y:0}) on a {screen.X:0}×{screen.Y:0} canvas, legend below at y {legend.Position.Y:0}");
    }

    /// <summary>Picking a board row must select that villager, show them in the inspector and point the camera at them.</summary>
    private void CheckBoardPick(Spg.Core.Simulation sim, int id)
    {
        if (_main.Villagers.SelectedId != id)
        {
            throw new InvalidOperationException($"the board's top row selected {_main.Villagers.SelectedId?.ToString() ?? "nobody"}, expected {id}");
        }

        var villager = sim.Context.FindVillager(id) ?? throw new InvalidOperationException($"villager {id} is gone");
        if (!_main.Hud.InspectorText.StartsWith(villager.FullName, StringComparison.Ordinal))
        {
            var shown = _main.Hud.InspectorText.Split('\n')[0];
            throw new InvalidOperationException($"the inspector shows '{shown}', expected {villager.FullName}");
        }

        var camera = _main.Camera;
        // Where they stood when picked: they keep walking (fast at 1x), the camera glides to the pick point.
        if (!camera.Focused || _boardPickAt is not { } at || camera.TargetPosition.DistanceTo(at) > 1)
        {
            throw new InvalidOperationException($"the camera is not heading to villager {id} (focused {camera.Focused}, target {camera.TargetPosition})");
        }
    }

    private static void Press(Key key)
    {
        Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = true });
        Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = false });
    }

    /// <summary>
    /// One key per frame (parsed input is dispatched on the next frame): each speed key must select its configured
    /// speed, the pause key must pause and resume. Returns true when every key has been checked.
    /// </summary>
    private bool StepKeyCheck()
    {
        var speeds = Spg.Core.Config.ConfigLoader.LoadDefault().Presentation.Speeds;
        if (!double.IsNaN(_expectedSpeed) && Math.Abs(_main.Speed - _expectedSpeed) > 1e-9)
        {
            throw new InvalidOperationException($"key check {_keyStep}: speed is {_main.Speed}, expected {_expectedSpeed}");
        }

        if (_keyStep < speeds.Count)
        {
            Press(KeyBindings.Speed(_keyStep));
            _expectedSpeed = speeds[_keyStep];
        }
        else if (_keyStep == speeds.Count)
        {
            Press(KeyBindings.Pause);
            _expectedSpeed = 0;
        }
        else if (_keyStep == speeds.Count + 1)
        {
            Press(KeyBindings.Pause);
            _expectedSpeed = speeds[^1];
        }
        else
        {
            Print($"speed keys OK ({string.Join(", ", speeds)}), pause key OK");
            return true;
        }

        _keyStep++;
        return false;
    }

    private void Fail(string reason)
    {
        _phase = Phase.Done;
        GD.PrintErr("SMOKE TEST FAILED: " + reason);
        GetTree().Quit(1);
    }
}
