using Godot;
using Spg.Core.Judgment;
using Spg.Core.Model;
using Spg.Core.Runs;
using Spg.Core.Text;
using Spg.Playtest;
using Spg.Playtest.Records;

namespace StopPlayingGod.Tests;

/// <summary>
/// Headless end-to-end check: loads the main scene, fast-forwards a few in-game years, uses Bless, Smite and
/// Reset through the same methods the HUD calls, waits for the Verdict screen, starts a new world, then exits
/// 0 ("SMOKE TEST PASSED") or 1 with the reason. The playtest log (D88) records into its own folder, which is
/// emptied before and after, so a smoke run never mixes with real playtests.
/// </summary>
public sealed partial class SmokeTest : Node
{
    private const int TimeoutFrames = 580;

    /// <summary>Real time to wait for Godot's tooltip window after hovering a button (its delay, 0.5 s, is real time).</summary>
    private const ulong TooltipWaitMs = 2000;

    /// <summary>The smoke test's own playtest folder (never the player's user://playtests).</summary>
    private const string PlaytestFolder = "user://playtests-smoke";
    private const int Years = 4;

    /// <summary>Hours of the day at which the lost-town check may run: people are up and have had time to walk out.</summary>
    private const int DaytimeFrom = 10;
    private const int DaytimeTo = 16;

    /// <summary>Ticks per frame while waiting for the first prayer (they start after year 12).</summary>
    private const int PrayerTurbo = 50;

    private Main _main = null!;
    private Phase _phase = Phase.Growing;
    /// <summary>720p, 1080p, 1440p and two 21:9 screens.</summary>
    private static readonly Vector2I[] VoidSizes = [new(1280, 720), new(1920, 1080), new(2560, 1440), new(2560, 1080), new(3440, 1440)];

    private int _voidSize;
    private readonly List<int> _verdictSteps = new();
    private int _skipFrames;
    private int _frame;
    private int _keyStep;
    private double _expectedSpeed = double.NaN;
    private int? _boardPick;
    private Villager? _tied;
    private List<Tie> _tiesBefore = [];
    private List<Grief> _griefsBefore = [];
    private Vector2? _boardPickAt;
    private int _boardPickFrame;
    private bool _legendWasExpanded;
    private int _prayerFrame;
    private (int K, int N) _crowdLast;
    private int _grantedPrayer;
    private readonly List<Demand> _longDemands = new();
    private bool _socialCardsChecked;
    private bool _roleCardsChecked;
    private int _oneFrame = -1;
    private int? _blessedOne;
    private Spg.Core.Model.TilePos _firePlot;
    private long _fireTick;
    private double _frozenPrint;
    private bool _sawFire;
    private bool _movedAfterPause;
    private ulong _hoverStartMs;
    private bool _tooltipFlipped;
    private bool _lostSet;
    private CardFacts? _cardFacts;
    private string[] _archivesBefore = [];

    private enum Phase
    {
        Growing,
        CheckingKeys,
        WaitingForBoard,
        CheckingBoardPick,
        CheckingBoardWithLegend,
        WaitingForPowers,
        CheckingOnePower,
        WaitingForPrayer,
        CheckingPrayer,
        WaitingForGrant,
        CheckingMap720,
        CheckingMap1080,
        CheckingVoid,
        CheckingMapBack,
        CheckingCrowds,
        CheckingCrowdInspector,
        CheckingEmotes,
        CheckingTies,
        CheckingFxFreeze,
        CheckingFireEnds,
        WaitingForDay,
        CheckingLost,
        CheckingPause,
        CheckingCardFacts,
        CheckingLongDemands,
        CheckingTooltip,
        CheckingLargeWindow,
        CheckingTooltipRunning,
        CheckingTooltipPausedAgain,
        WaitingForVerdict,
        CheckingEndPanel,
        CheckingLongestVerdict,
        WaitingForUnrecordedVerdict,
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

        // B03 (D102): this test is launched without --playtest-log, so a plain launch must not record – whatever an
        // older build left in this machine's ui.cfg. The test then turns the log on itself to check it.
        if (PlaytestTap.OnFromCommandLine())
        {
            Fail("a launch without --playtest-log would record a playtest log");
            return;
        }

        Print("playtest log: off for a launch without --playtest-log");
        _main = main;
        _main.FixedSeed = 42;
        _main.PlaytestEnabled = true;
        _main.PlaytestFolder = PlaytestFolder;
        _main.ArchiveFolder = null; // a test run never writes into the player's user://runs (D94)
        _archivesBefore = RunArchive.Files(RunArchive.Folder);
        ClearPlaytestFolder();
        System.IO.File.WriteAllText(ProjectSettings.GlobalizePath(PlaytestFolder), string.Empty); // no folder can be made here until CheckFailedSaves clears it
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
                CheckMinimumWindow();
                CheckTopBarFits();
                CheckCatalog();
                if (!_main.Hud.Recording || !_main.Hud.RecLabel.IsVisibleInTree() || _main.Playtest.Log is null)
                {
                    throw new InvalidOperationException("the playtest log is on but the REC label is not shown (or nothing records)");
                }

                Print("REC shows in the top bar while the playtest log records");
                var version = _main.Hud.VersionLabel;
                if (!version.IsVisibleInTree() || !System.Text.RegularExpressions.Regex.IsMatch(version.Text, $"^v{System.Text.RegularExpressions.Regex.Escape(Spg.Core.CoreInfo.Version)} · [0-9a-f]{{7}}$"))
                {
                    throw new InvalidOperationException($"the side panel does not say which build this is: \"{version.Text}\"");
                }

                Print($"the side panel names the build: {version.Text}");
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

                Print($"keys {KeyBindings.Name(KeyBindings.Bless)} and {KeyBindings.Name(KeyBindings.Smite)} applied Bless and Smite");
                _phase = Phase.CheckingOnePower;
                break;

            case Phase.CheckingOnePower:
                if (!StepOnePower(sim))
                {
                    return;
                }

                _main.TurboTicksPerFrame = PrayerTurbo;
                _phase = Phase.WaitingForPrayer;
                break;

            case Phase.WaitingForPrayer:
                if (sim.State.Demands.All<Petition>().Count == 0)
                {
                    return;
                }

                // At normal speed: with a game hour per frame people run two tiles between the light being placed and the check.
                _main.TurboTicksPerFrame = 0;
                _prayerFrame = _frame;
                _phase = Phase.CheckingPrayer;
                break;

            case Phase.CheckingPrayer:
                // Two frames for the HUD to bind and lay out the card.
                if (_frame < _prayerFrame + 2)
                {
                    return;
                }

                var prayers = sim.State.Demands.All<Petition>();
                if (prayers.Count == 0)
                {
                    _main.TurboTicksPerFrame = PrayerTurbo;
                    _phase = Phase.WaitingForPrayer;
                    return;
                }

                var rail = _main.Hud.Rail;
                var slot = rail.SlotOf(prayers[0].Id);
                if (slot < 0 || !rail.CanPress(slot, Petition.GrantOption))
                {
                    return;
                }

                CheckRail(sim);
                CheckFindAndLight(sim, prayers[0], slot);
                _grantedPrayer = prayers[0].Id;
                rail.PressOption(slot, Petition.GrantOption);
                _main.TurboTicksPerFrame = 1;
                _phase = Phase.WaitingForGrant;
                break;

            case Phase.WaitingForGrant:
                if (!sim.State.Log.OfKind(TownActionKinds.Petition).Any(r => r.HasTag(TownActionKinds.GrantedTag)))
                {
                    return;
                }

                if (sim.State.Demands.Find<Demand>(_grantedPrayer) is not null)
                {
                    throw new InvalidOperationException("the granted prayer is still open");
                }

                // The card leaves with the next HUD refresh.
                if (_main.Hud.Rail.VisibleCards != sim.State.Demands.Count)
                {
                    return;
                }

                Print($"Grant on the card answered prayer {_grantedPrayer}; {_main.Hud.Rail.VisibleCards} card(s) left");
                _main.TurboTicksPerFrame = 0;
                _main.SetSpeed(0);
                _prayerFrame = _frame;
                _phase = Phase.CheckingMap720;
                break;

            case Phase.CheckingMap720:
                if (_frame < _prayerFrame + 2)
                {
                    return;
                }

                // Someone must be outdoors to be clicked: let an hour pass per frame until someone is (at most a day).
                _main.TurboTicksPerFrame = 0;
                if (IsolatedVillager(sim) is null && _frame < _prayerFrame + 30)
                {
                    _main.TurboTicksPerFrame = 1;
                    return;
                }

                CheckMap(sim, 1, new Vector2I(980, 536));
                GetWindow().Size = new Vector2I(1920, 1080);
                _prayerFrame = _frame;
                _phase = Phase.CheckingMap1080;
                break;

            case Phase.CheckingMap1080:
                // A few frames for the window, the stretch and the map viewport to follow the new size.
                if (_frame < _prayerFrame + 3)
                {
                    return;
                }

                CheckMap(sim, 1.5f, new Vector2I(1470, 804));
                CheckRail(sim);
                GoFar(0);
                _phase = Phase.CheckingVoid;
                break;

            case Phase.CheckingVoid:
                if (_frame < _prayerFrame + 3)
                {
                    return;
                }

                CheckNoVoid();
                if (++_voidSize < VoidSizes.Length)
                {
                    GoFar(_voidSize);
                    return;
                }

                GetWindow().Size = new Vector2I(1280, 720);
                _prayerFrame = _frame;
                _phase = Phase.CheckingMapBack;
                break;

            case Phase.CheckingMapBack:
                if (_frame < _prayerFrame + 3)
                {
                    return;
                }

                if (_main.MapViewportSize != new Vector2I(980, 536) || !Mathf.IsEqualApprox(_main.MapPixelScale, 1))
                {
                    throw new InvalidOperationException($"back at 1280×720 the map viewport is {_main.MapViewportSize} at scale {_main.MapPixelScale}");
                }

                _main.Camera.ShowValley(instant: true);
                CheckPeople(sim);

                // Make crowds on demand: with a cap of 1, any tile with two people on it is capped.
                _main.Villagers.Crowds.Cap = 1;
                _prayerFrame = _frame;
                _phase = Phase.CheckingCrowds;
                break;

            case Phase.CheckingCrowds:
                if (_frame < _prayerFrame + 2)
                {
                    return;
                }

                // Nine people may all stand apart this hour: let an hour pass per frame until two share a tile (at most a day).
                _main.TurboTicksPerFrame = 0;
                if (_main.Villagers.Crowds.CappedTiles.Count == 0 && _frame < _prayerFrame + 26)
                {
                    _main.TurboTicksPerFrame = 1;
                    return;
                }

                CheckBadgesMerge();
                _crowdLast = CheckCycling();
                _phase = Phase.CheckingCrowdInspector;
                _prayerFrame = _frame;
                break;

            case Phase.CheckingCrowdInspector:
                if (_frame < _prayerFrame + 1)
                {
                    return;
                }

                var line = $"{_crowdLast.K} of {_crowdLast.N} here";
                if (!_main.Hud.InspectorText.StartsWith(line, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException($"the inspector does not start with \"{line}\": {_main.Hud.InspectorText.Split('\n')[0]}");
                }

                Print($"inspector shows \"{line}\" for the villager picked from the crowd");
                _main.Villagers.Select(null);
                _prayerFrame = _frame;
                _phase = Phase.CheckingEmotes;
                break;

            case Phase.CheckingEmotes:
                if (_frame < _prayerFrame + 2)
                {
                    return; // the crowd cap (still 1) settles without the selection
                }

                CheckEmotes();
                _main.Villagers.Crowds.Cap = _main.Catalog.People.CrowdCap;
                StartTies(sim);
                _prayerFrame = _frame;
                _phase = Phase.CheckingTies;
                break;

            case Phase.CheckingTies:
                if (_frame < _prayerFrame + 2)
                {
                    return; // the lines and the inspector follow the selection on the next frame
                }

                CheckTies(sim);
                CheckGait();
                CheckFights(sim);
                CheckAnswers(sim);
                StartFxFreeze(sim);
                _prayerFrame = _frame;
                _phase = Phase.CheckingFxFreeze;
                break;

            case Phase.CheckingFxFreeze:
                if (_frame < _prayerFrame + 3)
                {
                    return;
                }

                CheckFxFrozen();

                // Now let game time run at 4× until the burned house's fire and smoke must be over (Engine.TimeScale
                // only makes those game hours pass in fewer headless frames).
                _main.SetSpeed(4);
                Engine.TimeScale = 20;
                _phase = Phase.CheckingFireEnds;
                break;

            case Phase.CheckingFireEnds:
                _sawFire |= _main.Fx.ParticlesOf(_firePlot) > 0;
                _movedAfterPause |= !_main.Fx.Fingerprint.Equals(_frozenPrint);
                if (_main.Clock.Now - _fireTick < FxLayer.FireTraceHours + 1)
                {
                    return;
                }

                Engine.TimeScale = 1; // the wait below runs at a pace where no frame skips the day
                CheckFireEnded(sim);
                _phase = Phase.WaitingForDay;
                break;

            case Phase.WaitingForDay:
                // The fire ends at whatever hour this machine's frame rate made it; the lost-town check needs people
                // outdoors, so at night the town runs on.
                if (sim.Clock.HourOfDay(sim.State.Tick) is < DaytimeFrom or > DaytimeTo)
                {
                    return;
                }

                _main.SetSpeed(0);
                _lostSet = false;
                _prayerFrame = _frame;
                _phase = Phase.CheckingLost;
                break;

            case Phase.CheckingLost:
                if (_frame < _prayerFrame + 1)
                {
                    return;
                }

                if (!_lostSet)
                {
                    if (_main.LostLook.Active)
                    {
                        throw new InvalidOperationException("the lost-town look is on in a town Core does not call lost");
                    }

                    sim.State.IsLost = true; // what Core's ChaosSystem sets at chaos 100 (test-only flip, undone below)
                    _lostSet = true;
                    _prayerFrame = _frame;
                    return;
                }

                var lostOn = _main.LostLook.Active && _main.LostLook.Material?.Shader is not null;
                CheckHushed();
                sim.State.IsLost = false;
                if (!lostOn)
                {
                    throw new InvalidOperationException("Core reports the town lost but the lost-town palette did not turn on");
                }

                Print("lost town: the desaturated palette turns on the frame Core reports IsLost (and is off before)");
                _prayerFrame = _frame;
                _phase = Phase.CheckingPause;
                break;


            case Phase.CheckingPause:
                if (_frame < _prayerFrame + 2)
                {
                    return;
                }

                CheckPauseIsForLooking(sim);
                Press(KeyBindings.MarkTooMuch); // a marker works while paused
                _cardFacts = new CardFacts(_main);
                _phase = Phase.CheckingCardFacts;
                break;

            case Phase.CheckingCardFacts:
                if (!_cardFacts!.Step())
                {
                    return;
                }

                Print(_cardFacts.Summary);
                ShowLongestSocialDemands(sim);
                _prayerFrame = _frame;
                _phase = Phase.CheckingLongDemands;
                break;

            case Phase.CheckingLongDemands:
                // Three frames for the HUD to bind the cards and settle their layout.
                if (_frame < _prayerFrame + 3)
                {
                    return;
                }

                CheckRail(sim);
                if (!_socialCardsChecked)
                {
                    _socialCardsChecked = true;
                    CheckFeudInspector(sim);
                    ShowLongestRoleDemands(sim);
                    _prayerFrame = _frame;
                    return;
                }

                if (!_roleCardsChecked)
                {
                    _roleCardsChecked = true;
                    ShowLongestDemands(sim);
                    _prayerFrame = _frame;
                    return;
                }

                CheckMarker();
                var inspector = _main.Hud.InspectorText;
                if (!inspector.Contains("Home: ", StringComparison.Ordinal) || (!inspector.Contains("this year", StringComparison.Ordinal) && !inspector.Contains("Laws broken: never", StringComparison.Ordinal)))
                {
                    throw new InvalidOperationException("the inspector does not hold the deciding facts: " + inspector.Replace("\n", " | ", StringComparison.Ordinal));
                }

                var cards = _main.Hud.Rail;
                Print($"{cards.VisibleCards} cards with the longest texts fit the rail and show every word: \"{cards.CardTitle(1)}\" " +
                      $"({cards.CardRect(0).Size.X:0}×{cards.CardRect(0).Size.Y:0} px each, rail {cards.RailRect.Position.Y:0}–{cards.RailRect.End.Y:0} px, map ends at {_main.MapRect.End.Y:0} px)");
                CheckTheme();
                CheckDisabledLook();
                CheckLabelsFit("1280×720");
                CheckLongestTopBar(sim);
                CheckVerdictTitlesFit(sim);
                Hover(_main.Hud.BlessButton.GetGlobalRect().GetCenter());
                _hoverStartMs = Time.GetTicksMsec();
                _phase = Phase.CheckingTooltip;
                break;

            case Phase.CheckingTooltip:
                if (FindTooltip() is not { } tooltip)
                {
                    if (Time.GetTicksMsec() > _hoverStartMs + TooltipWaitMs)
                    {
                        throw new InvalidOperationException($"no tooltip window appeared within {TooltipWaitMs} ms of hovering Bless");
                    }

                    return;
                }

                CheckTooltipTheme(tooltip);
                Hover(new Vector2(4, 4)); // off the button, so the tooltip closes
                GetWindow().Size = new Vector2I(1920, 1080);
                _prayerFrame = _frame;
                _phase = Phase.CheckingLargeWindow;
                break;

            case Phase.CheckingLargeWindow:
                if (_frame < _prayerFrame + 3)
                {
                    return;
                }

                CheckLabelsFit("1920×1080");
                for (var card = 0; card < DemandRail.Slots; card++)
                {
                    if (!_main.Hud.Rail.CardShowsAllText(card))
                    {
                        throw new InvalidOperationException($"at 1920×1080 card {card} cuts its text");
                    }
                }

                GetWindow().Size = new Vector2I(1280, 720);
                sim.State.Demands.Open.RemoveAll(_longDemands.Contains);

                // B08: rest the cursor on Bless while paused, then unpause without moving it.
                Hover(_main.Hud.BlessButton.GetGlobalRect().GetCenter());
                _hoverStartMs = Time.GetTicksMsec();
                _tooltipFlipped = false;
                _phase = Phase.CheckingTooltipRunning;
                break;

            case Phase.CheckingTooltipRunning:
            case Phase.CheckingTooltipPausedAgain:
                if (!StepTooltipFollowsPause())
                {
                    return;
                }

                if (_phase == Phase.CheckingTooltipRunning)
                {
                    _hoverStartMs = Time.GetTicksMsec();
                    _tooltipFlipped = false;
                    _phase = Phase.CheckingTooltipPausedAgain;
                    return;
                }

                Hover(new Vector2(4, 4));

                CheckLawLinesFit(sim);
                _main.FxTimeScale = 0.02f; // the ending in about a dozen frames

                // Still paused: THE RESET is the one command that works while time stands still.
                _main.UseReset();
                _phase = Phase.WaitingForVerdict;
                break;

            case Phase.WaitingForVerdict:
                if (!_main.Verdict.Complete)
                {
                    if (sim.State.RunEnded && _main.Emotes.Active > 0)
                    {
                        throw new InvalidOperationException($"{_main.Emotes.Active} balloons over an empty valley");
                    }

                    _verdictSteps.Add(_main.Verdict.Showing ? _main.Verdict.LinesShown : -1);
                    return;
                }

                CheckEnding();
                var verdict = _main.Verdict.Current ?? throw new InvalidOperationException("Verdict screen has no verdict");
                if (sim.State.Population != 0 || !sim.State.RunEnded)
                {
                    throw new InvalidOperationException("Reset did not wipe the town");
                }

                Print("THE RESET worked while time stood still");
                if (_main.LastArchivePath is not null)
                {
                    throw new InvalidOperationException($"a test run archived itself to {_main.LastArchivePath}");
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

                if (!_main.Playtest.EndPanel.Showing)
                {
                    throw new InvalidOperationException("the playtest questions did not appear with the Verdict");
                }

                _prayerFrame = _frame;
                _phase = Phase.CheckingEndPanel;
                break;

            case Phase.CheckingEndPanel:
                if (_frame < _prayerFrame + 2)
                {
                    return; // the panel lays out on the next frame
                }

                CheckPlaytestFiles();
                ShowLongestVerdict(sim);
                _prayerFrame = _frame;
                _phase = Phase.CheckingLongestVerdict;
                break;

            case Phase.CheckingLongestVerdict:
                if (_frame < _prayerFrame + 3)
                {
                    return; // the lines wrap and the panel lays out on the next frames
                }

                CheckLongestVerdictFits();

                // Off: a new world without the log writes nothing and shows no REC.
                _main.Playtest.Enabled = false;
                if (_main.Speed != 0)
                {
                    throw new InvalidOperationException("the run should have ended paused (THE RESET while paused)");
                }

                _main.BeginNewWorld(43); // what "Begin a new world" does
                if (_main.Sim.State.Population != 2 || _main.IsShowingVerdict)
                {
                    throw new InvalidOperationException("New world did not start cleanly");
                }

                // B05: a new world runs at the default speed (1×), even when the old run ended paused.
                var defaultSpeed = sim.Config.Presentation.Speeds[sim.Config.Presentation.DefaultSpeedIndex];
                if (_main.Speed != defaultSpeed)
                {
                    throw new InvalidOperationException($"a new world starts at speed {_main.Speed}, not {defaultSpeed}× (the old run ended paused)");
                }

                Print($"a new world begun from a paused Verdict runs at {defaultSpeed}×");

                if (_main.Hud.Recording || _main.Playtest.Log is not null || _main.Playtest.EndPanel.Showing)
                {
                    throw new InvalidOperationException("with the playtest log off, REC, a log or the questions are still there");
                }

                _main.SetSpeed(0);
                _main.UseReset();
                _phase = Phase.WaitingForUnrecordedVerdict;
                break;

            case Phase.WaitingForUnrecordedVerdict:
                if (!_main.Verdict.Complete)
                {
                    // A key skips the pause on the empty valley, the fade and every line.
                    Press(KeyBindings.Recentre);
                    if (++_skipFrames > 2)
                    {
                        throw new InvalidOperationException("a key press did not skip to the end of the Verdict");
                    }

                    return;
                }

                Print("a key press skips straight to the whole Verdict");
                var files = DirAccess.GetFilesAt(PlaytestFolder);
                if (files.Length != 2 || _main.Playtest.EndPanel.Showing)
                {
                    throw new InvalidOperationException($"with the playtest log off a run wrote files or showed the questions: {string.Join(", ", files)}");
                }

                Print($"playtest log off: a whole run wrote nothing ({files.Length} files from the recorded run only), no questions shown");
                ClearPlaytestFolder();
                CheckNoArchives();
                _phase = Phase.Done;
                Print($"done in {_frame} frames");
                GD.Print("SMOKE TEST PASSED");
                GetTree().Quit(0);
                break;
        }
    }

    /// <summary>
    /// Every sprite the game asks for is in the catalog, every catalog entry loads with its regions inside their sheets
    /// (a missing texture is a failure, never a blank), and the world was built from it.
    /// </summary>
    private void CheckCatalog()
    {
        var catalog = _main.Catalog;
        var problems = catalog.Validate();
        if (problems.Count > 0)
        {
            throw new InvalidOperationException("the sprite catalog is incomplete: " + string.Join("; ", problems));
        }

        var keys = 0;
        var pieces = 0;
        foreach (var key in catalog.Keys)
        {
            var sprite = catalog.Get(key);
            if (sprite.Pieces.Count == 0 || sprite.Size.X <= 0 || sprite.Size.Y <= 0)
            {
                throw new InvalidOperationException($"catalog sprite '{key}' is empty");
            }

            foreach (var piece in sprite.Pieces)
            {
                var sheet = piece.Texture?.GetSize() ?? Vector2.Zero;
                if (piece.Texture is null || piece.Region.Size.X <= 0 || piece.Region.End.X > sheet.X || piece.Region.End.Y > sheet.Y)
                {
                    throw new InvalidOperationException($"catalog sprite '{key}' has a piece outside its sheet ({piece.Region} of {sheet})");
                }

                pieces++;
            }

            keys++;
        }

        if (_main.Town.Terrain.CellCount == 0 || _main.Town.Buildings.SpriteCount == 0)
        {
            throw new InvalidOperationException("the world was not built from the catalog (no terrain cells or no building sprites)");
        }

        var villagerArt = _main.Villagers.Sprites ?? throw new InvalidOperationException("the villager layer has no sprites");
        if (villagerArt.Material.Shader is null || SpriteKeys.Bodies.Any(b => !catalog.Has(b + ".0")) || villagerArt.Prop(Spg.Core.Model.Activity.Build) is null)
        {
            throw new InvalidOperationException("villager bodies, props or the palette shader did not load");
        }

        var effects = SpriteKeys.Emotes.Concat(SpriteKeys.Effects).Concat(SpriteKeys.EffectFamilies.SelectMany(f => catalog.Family(f).Select((_, i) => $"{f}.{i}"))).ToList();
        if (effects.Any(k => !catalog.Has(k)) || _main.LostLook.Material?.Shader is null || catalog.People.EmoteBudget < 1)
        {
            throw new InvalidOperationException("an effect or emote key, the lost-town shader or the emote budget is missing");
        }

        Print($"effects and emotes: {effects.Count} keys load ({SpriteKeys.Emotes.Count} balloons, the rest generated in the Tiny palette), lost-town shader ready, emote budget {catalog.People.EmoteBudget}");
        Print($"sprite catalog: {keys} keys, {pieces} pieces, all load (villagers: {SpriteKeys.Bodies.Count()} bodies, 3 props, palette shader); terrain {_main.Town.Terrain.CellCount} cells, {_main.Town.Buildings.SpriteCount} building sprites");
    }

    /// <summary>
    /// At this window size: the map viewport renders at the PHYSICAL size of the map on screen (no upscaling), the
    /// default view follows D90 (fit at 1280×720, a whole-number 2× at 1920×1080), and at fit and at 2× a click on each
    /// of a house's four tiles finds that house (and the tile beside it does not), and a click on a villager selects
    /// them. Screen points come from the camera's own centre and zoom, not from Main's conversion, so a wrong conversion fails.
    /// </summary>
    private void GoFar(int size)
    {
        // Zoomed out before the window grows: the view must follow the new size by itself.
        _main.Camera.LookAt(_main.Town.Valley.End * 2, 0);
        GetWindow().Size = VoidSizes[size];
        _prayerFrame = _frame;
    }

    /// <summary>At every zoom the wheel offers, panned as far as it goes each way, the map ends on ground, never on black (F1).</summary>
    private void CheckNoVoid()
    {
        var camera = _main.Camera;
        CheckGround("after the window grew");
        var levels = camera.ZoomLevels().ToArray();
        foreach (var zoom in levels.Append(0))
        {
            foreach (var way in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) })
            {
                camera.LookAt(way * 100_000, zoom);
                CheckGround($"at zoom {zoom:0.###} panned to {way}");
            }
        }

        var valleys = _main.VisibleWorld().Size.Y / _main.Town.Valley.Size.Y;
        Print($"no void at {VoidSizes[_voidSize]}: {levels.Length} wheel zooms, farthest {levels[0]:0.###} ({valleys:0.0} valley heights at the limit)");
    }

    private void CheckGround(string when)
    {
        var view = _main.VisibleWorld();
        foreach (var corner in new[] { view.Position, view.End, new Vector2(view.Position.X, view.End.Y), new Vector2(view.End.X, view.Position.Y) })
        {
            if (!_main.Town.Terrain.HasGround((Vector2I)(corner / Main.TileSize).Floor()))
            {
                throw new InvalidOperationException($"{VoidSizes[_voidSize]} {when}: the view {view} shows the void at {corner}");
            }
        }
    }

    private void CheckMap(Spg.Core.Simulation sim, float scale, Vector2I size)
    {
        var map = _main.MapRect;
        var physical = new Vector2I(Mathf.FloorToInt((map.Size.X * _main.MapPixelScale) + 0.01f), Mathf.FloorToInt((map.Size.Y * _main.MapPixelScale) + 0.01f));
        if (!Mathf.IsEqualApprox(_main.MapPixelScale, scale) || _main.MapViewportSize != physical || physical != size)
        {
            throw new InvalidOperationException($"map viewport renders at {_main.MapViewportSize} for a {map.Size} map at scale {_main.MapPixelScale} (expected {size} at {scale})");
        }

        var camera = _main.Camera;
        camera.ShowValley(instant: true);
        var art = camera.ArtZoom;
        var expectedDefault = scale > 1.2f ? 2f : camera.FitZoom() * Main.TileSize / _main.Catalog.TilePixels;
        if (!Mathf.IsEqualApprox(art, expectedDefault))
        {
            throw new InvalidOperationException($"default art zoom is {art:0.###} at {size}, expected {expectedDefault:0.###} (D90)");
        }

        var house = sim.State.Houses[^1];
        var villager = IsolatedVillager(sim) ?? throw new InvalidOperationException("no villager stands alone on the map to click");
        var artScale = Main.TileSize / _main.Catalog.TilePixels;
        foreach (var zoom in new[] { camera.FitZoom(), 2 / artScale })
        {
            camera.LookAt(new Vector2(house.Tile.X, house.Tile.Y) * Main.TileSize, zoom);
            var footprint = TileMapping.HouseFootprint(house.Tile);
            for (var dy = 0; dy < 2; dy++)
            {
                for (var dx = 0; dx < 2; dx++)
                {
                    foreach (var corner in new[] { new Vector2(0.5f, 0.5f), new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f) })
                    {
                        var world = (new Vector2(footprint.Position.X + dx, footprint.Position.Y + dy) + corner) * Main.TileSize;
                        var at = OnScreen(world);
                        if (_main.HouseAtScreen(at) != house.Id)
                        {
                            throw new InvalidOperationException($"a click at {at} on tile ({footprint.Position.X + dx}, {footprint.Position.Y + dy}) of house {house.Id} found {_main.HouseAtScreen(at)?.ToString() ?? "nothing"} (zoom {zoom:0.###}, {size})");
                        }
                    }
                }
            }

            var beside = OnScreen(new Vector2(footprint.Position.X - 0.5f, footprint.Position.Y + 0.5f) * Main.TileSize);
            if (_main.HouseAtScreen(beside) == house.Id)
            {
                throw new InvalidOperationException($"the tile left of house {house.Id} also counts as the house (zoom {zoom:0.###}, {size})");
            }

            var feet = _main.Villagers.PositionOf(villager)!.Value;
            camera.LookAt(feet, zoom);
            var body = OnScreen(_main.Villagers.BodyOf(villager) ?? throw new InvalidOperationException($"villager {villager} is not drawn"));
            if (_main.ClickMap(body) != villager)
            {
                throw new InvalidOperationException($"a click at {body} on villager {villager} selected {_main.Villagers.SelectedId?.ToString() ?? "nobody"} (zoom {zoom:0.###}, {size})");
            }

            if (_main.Villagers.OutlineOf(villager) != VillagerArt.Mode.Selected)
            {
                throw new InvalidOperationException($"selected villager {villager} has no selection outline ({_main.Villagers.OutlineOf(villager)?.ToString() ?? "none"})");
            }
        }

        // Numbers on the map: crisp text at a fixed on-screen size (≈ 10 px digits) whatever the zoom or window.
        var badges = _main.Badges;
        var occupied = sim.State.Houses.Count(h => sim.State.Villagers.Any(v => v.HomeId == h.Id));
        if (badges.PhysicalFontSize != Mathf.RoundToInt(MapBadges.FontSize * scale) || badges.HouseBadgeCount != occupied)
        {
            throw new InvalidOperationException($"map badges: font {badges.PhysicalFontSize} px for scale {scale} (expected {Mathf.RoundToInt(MapBadges.FontSize * scale)}), {badges.HouseBadgeCount} house counts for {occupied} occupied houses");
        }

        camera.ShowValley(instant: true);
        Print($"map at {size.X}×{size.Y} physical px (scale {scale}), default art zoom {art:0.###}; house {house.Id} hit on all 4 tiles and villager {villager} by click (outlined) at fit and 2×; {badges.HouseBadgeCount} house counts at {badges.PhysicalFontSize} px");
    }

    /// <summary>
    /// Where a world point is on screen, worked out from the camera's centre and zoom and the map's place on screen –
    /// independently of <see cref="Main.WorldToScreen"/>.
    /// </summary>
    private Vector2 OnScreen(Vector2 world)
    {
        var camera = _main.Camera;
        var viewport = new Vector2(_main.MapViewportSize.X, _main.MapViewportSize.Y);
        var physical = ((world - camera.GetScreenCenterPosition()) * camera.Zoom.X) + (viewport / 2);
        var screen = _main.MapRect.Position + (physical / _main.MapPixelScale);
        if (!_main.MapRect.HasPoint(screen))
        {
            throw new InvalidOperationException($"world point {world} is off the map on screen ({screen} not in {_main.MapRect})");
        }

        return screen;
    }

    /// <summary>
    /// People: children are drawn smaller than adults; trees, buildings and people share the y-sorted node, each
    /// villager row carrying the palette-swap material.
    /// </summary>
    private void CheckPeople(Spg.Core.Simulation sim)
    {
        var layer = _main.Villagers;
        var child = sim.State.Villagers.FirstOrDefault(v => v.Stage == Spg.Core.Model.LifeStage.Child);
        var adult = sim.State.Villagers.FirstOrDefault(v => v.Stage == Spg.Core.Model.LifeStage.Adult);
        if (child is null || adult is null || !(layer.DrawnHeight(child.Id) < layer.DrawnHeight(adult.Id) * 0.9f))
        {
            throw new InvalidOperationException($"children are not drawn smaller than adults ({(child is null ? "no child" : layer.DrawnHeight(child.Id))} vs {(adult is null ? "no adult" : layer.DrawnHeight(adult.Id))})");
        }

        var sorted = _main.Sorted;
        var material = layer.Sprites!.Material;
        if (!sorted.YSortEnabled || layer.Rows.Count == 0 || layer.Rows.Any(r => r.GetParent() != sorted || r.Material != material)
            || _main.Town.Buildings.Rows.Any(r => r.GetParent() != sorted) || _main.Town.Terrain.Decor.GetParent() != sorted || !_main.Town.Terrain.Decor.YSortEnabled)
        {
            throw new InvalidOperationException("trees, building rows and villager rows must all sit in the y-sorted world node (villager rows with the palette shader)");
        }

        Print($"people: child drawn {layer.DrawnHeight(child.Id):0} px tall vs adult {layer.DrawnHeight(adult.Id):0}; {layer.Rows.Count} villager rows, {_main.Town.Buildings.Rows.Count()} building rows and the trees y-sorted together");
    }

    /// <summary>One "+N" badge per cluster of 8-connected capped tiles (counted here independently), with every hidden person counted.</summary>
    private void CheckBadgesMerge()
    {
        var crowds = _main.Villagers.Crowds;
        var capped = crowds.CappedTiles.ToHashSet();
        if (capped.Count < 1)
        {
            throw new InvalidOperationException("with a crowd cap of 1 no tile is capped – nothing to check");
        }

        var clusters = new List<List<Vector2I>>();
        var seen = new HashSet<Vector2I>();
        foreach (var start in capped)
        {
            if (!seen.Add(start))
            {
                continue;
            }

            var cluster = new List<Vector2I>();
            var todo = new Queue<Vector2I>([start]);
            while (todo.TryDequeue(out var t))
            {
                cluster.Add(t);
                for (var dy = -1; dy <= 1; dy++)
                {
                    for (var dx = -1; dx <= 1; dx++)
                    {
                        var n = t + new Vector2I(dx, dy);
                        if (capped.Contains(n) && seen.Add(n))
                        {
                            todo.Enqueue(n);
                        }
                    }
                }
            }

            clusters.Add(cluster);
        }

        var badges = crowds.Badges;
        if (badges.Count != clusters.Count || badges.Sum(b => b.Count) != crowds.HiddenCount || _main.Badges.CrowdBadgeCount != badges.Count)
        {
            throw new InvalidOperationException($"{badges.Count} crowd badges (drawn {_main.Badges.CrowdBadgeCount}) for {clusters.Count} clusters of capped tiles; badges count {badges.Sum(b => b.Count)} of {crowds.HiddenCount} hidden");
        }

        // A packed plaza, built on the same Crowds logic: 3 × 3 tiles of 8 people each at the game's cap → ONE badge
        // "+18" over the plaza's middle column, and a lone capped tile two tiles away gets its own.
        var plaza = _main.Sim.Layout.Plaza;
        var test = new Crowds(_main.Catalog.People.CrowdCap);
        var cap = test.Cap;
        var walkers = new List<Walker>();
        var id = 100_000;
        for (var dy = -1; dy <= 1; dy++)
        {
            for (var dx = -1; dx <= 1; dx++)
            {
                for (var k = 0; k < cap + 6; k++)
                {
                    walkers.Add(new Walker { Id = id++, Spot = new Vector2I(plaza.X + dx, plaza.Y + dy) });
                }
            }
        }

        for (var k = 0; k < cap + 2; k++)
        {
            walkers.Add(new Walker { Id = id++, Spot = new Vector2I(plaza.X + 3, plaza.Y) });
        }

        test.Regroup(walkers);
        test.Update(_ => true, null, Main.TileSize);
        var plazaBadge = test.Badges.FirstOrDefault(b => Mathf.Abs(b.At.X - ((plaza.X + 0.5f) * Main.TileSize)) < 1);
        if (test.Badges.Count != 2 || plazaBadge.Count != 9 * 6 || test.Badges.Sum(b => b.Count) != (9 * 6) + 2)
        {
            throw new InvalidOperationException($"a packed plaza ({cap + 6} on each of 9 tiles, cap {cap}) gave badges [{string.Join(", ", test.Badges.Select(b => $"+{b.Count} at {b.At}"))}], expected one +54 over the plaza and one +2");
        }

        Print($"crowd badges: live {capped.Count} capped tiles in {clusters.Count} clusters → {badges.Count} badges; a packed plaza (9 tiles × {cap + 6}, cap {cap}) → one \"+{plazaBadge.Count}\" badge, a lone tile beside it → its own");
    }

    /// <summary>
    /// Clicking a capped tile again and again visits everyone standing on it – drawn or hidden – in id order, then wraps.
    /// Returns the "k of n" the inspector should show for the last pick.
    /// </summary>
    private (int K, int N) CheckCycling()
    {
        var layer = _main.Villagers;
        var crowds = layer.Crowds;
        var tile = crowds.CappedTiles.MaxBy(t => layer.PeopleOn(t).Count);
        var expected = layer.PeopleOn(tile).Select(w => w.Id).ToList();
        if (expected.Count < 2 || !layer.PeopleOn(tile).Any(w => w.Hidden))
        {
            throw new InvalidOperationException($"capped tile {tile} has {expected.Count} people and none hidden");
        }

        var camera = _main.Camera;
        var centre = (new Vector2(tile.X, tile.Y) + new Vector2(0.5f, 0.5f)) * Main.TileSize;
        camera.LookAt(centre, camera.Zoom.X);
        var at = OnScreen(centre);
        layer.Select(null);
        var picked = new List<int>();
        for (var i = 0; i < expected.Count; i++)
        {
            picked.Add(_main.ClickMap(at) ?? -1);
        }

        var wrap = _main.ClickMap(at);
        if (!picked.SequenceEqual(expected) || wrap != expected[0])
        {
            throw new InvalidOperationException($"clicks on capped tile {tile} picked [{string.Join(", ", picked)}] then {wrap}, expected [{string.Join(", ", expected)}] then {expected[0]}");
        }

        // Leave the last one selected (k = n) and check the inspector line next frame.
        for (var i = 0; i < expected.Count - 1; i++)
        {
            _main.ClickMap(at);
        }

        var position = layer.SelectedInCrowd() ?? throw new InvalidOperationException("the picked villager is not reported as in a crowd");
        if (position != (expected.Count, expected.Count))
        {
            throw new InvalidOperationException($"the last pick on tile {tile} is {position.K} of {position.N}, expected {expected.Count} of {expected.Count}");
        }

        Print($"{expected.Count + 1} clicks on capped tile ({tile.X}, {tile.Y}) cycled through all {expected.Count} people on it by id ({expected.Count(id => layer.WalkerOf(id)!.Hidden)} of them hidden), then wrapped");
        return position;
    }

    /// <summary>The outdoor villager farthest from anyone else (at least a quarter tile), so a click on them can only mean them.</summary>
    private int? IsolatedVillager(Spg.Core.Simulation sim)
    {
        var layer = _main.Villagers;
        int? best = null;
        var bestGap = Main.TileSize * 0.25f;
        foreach (var v in sim.State.Villagers)
        {
            if (layer.PositionOf(v.Id) is not { } feet || layer.BodyOf(v.Id) is not { } body || layer.HitTest(body, 1) != v.Id)
            {
                continue; // indoors (not drawn) or hidden behind someone
            }

            var gap = sim.State.Villagers.Where(o => o.Id != v.Id && layer.PositionOf(o.Id) is not null)
                .Select(o => layer.PositionOf(o.Id)!.Value.DistanceTo(feet)).DefaultIfEmpty(float.MaxValue).Min();
            if (gap > bestGap)
            {
                bestGap = gap;
                best = v.Id;
            }
        }

        return best;
    }

    /// <summary>
    /// The demand rail at 1280×720: below the map and never over it, one card per open demand, each card stating
    /// what Core says and only the claim – a prayer's deciding fact line (its <c>Detail</c>) is never on the card –
    /// with every word and every button inside it.
    /// </summary>
    private void CheckRail(Spg.Core.Simulation sim)
    {
        var rail = _main.Hud.Rail;
        var map = _main.MapRect;
        var railRect = rail.RailRect;
        var view = GetViewport().GetVisibleRect().Size;
        if (railRect.Intersects(map) || railRect.End.Y > view.Y + 0.5f || railRect.End.X > view.X - Hud.SidePanelWidth + 0.5f)
        {
            throw new InvalidOperationException($"the demand rail {railRect} overlaps the map {map} or leaves the {view.X:0}×{view.Y:0} canvas");
        }

        var open = sim.State.Demands.Open;
        if (rail.VisibleCards != Math.Min(open.Count, DemandRail.Slots))
        {
            throw new InvalidOperationException($"{open.Count} open demands but {rail.VisibleCards} cards");
        }

        foreach (var demand in open)
        {
            var slot = rail.SlotOf(demand.Id);
            if (slot < 0)
            {
                throw new InvalidOperationException($"demand {demand.Id} ({demand.KindId}) has no card");
            }

            var rect = rail.CardRect(slot);
            if (!railRect.Encloses(rect) || rect.Intersects(map))
            {
                throw new InvalidOperationException($"card {slot} at {rect} is not inside the rail {railRect}, or covers the map {map}");
            }

            if (rail.CardTitle(slot) != demand.Title)
            {
                throw new InvalidOperationException($"card {slot} shows '{rail.CardTitle(slot)}', Core says '{demand.Title}'");
            }

            if (demand is Petition { Detail.Length: > 0 } p && rail.CardText(slot).Contains(p.Detail, StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"card {slot} shows the deciding fact \"{p.Detail}\" – cards state only the claim");
            }

            if (!rail.CardShowsAllText(slot))
            {
                throw new InvalidOperationException($"card {slot} cuts off its text or buttons ({rect.Size.X:0} px wide): \"{demand.Title}\" / \"{demand.Speech}\"");
            }

            foreach (var option in demand.Options.Where(o => o.Choosable))
            {
                var button = rail.OptionRect(slot, option.Id);
                if (!rect.Encloses(button) || button.Size.X < 20 || button.Size.Y < 16)
                {
                    throw new InvalidOperationException($"the '{option.Label}' button of card {slot} at {button} is not a usable button inside {rect}");
                }
            }

            if (demand.SubjectId is not null != rail.HasFind(slot))
            {
                throw new InvalidOperationException($"card {slot}: Find is {(rail.HasFind(slot) ? "shown" : "missing")} for a demand {(demand.SubjectId is null ? "about the whole town" : "about a villager")}");
            }
        }

        if (open.Count > 0)
        {
            var first = rail.CardRect(rail.SlotOf(open[0].Id));
            Print($"rail fits: \"{open[0].Title}\" ({first.Size.X:0}×{first.Size.Y:0} px at ({first.Position.X:0}, {first.Position.Y:0})), map {map.Size.X:0}×{map.Size.Y:0} above it, year {sim.Clock.YearAt(sim.State.Tick) + 1}, population {sim.State.Population}");
        }
    }

    /// <summary>
    /// Find on the card selects the one who prays, exactly like a click on them; the inspector then holds the facts the
    /// card does not show (design-v0.2 §2.5); a light stands over that villager, and it keeps a readable size on screen
    /// even with the camera pulled back as far as it goes.
    /// </summary>
    private void CheckFindAndLight(Spg.Core.Simulation sim, Petition prayer, int slot)
    {
        var petitioner = prayer.VillagerId;
        _main.Villagers.Select(null);
        _main.Hud.Rail.PressFind(slot);
        if (_main.Villagers.SelectedId != petitioner)
        {
            throw new InvalidOperationException($"Find selected {_main.Villagers.SelectedId?.ToString() ?? "nobody"}, the prayer is villager {petitioner}'s");
        }

        var lights = _main.PrayerLights;
        if (!_main.Villagers.IsPraying(petitioner) || lights.Count != sim.State.Demands.Open.Count(d => d.SubjectId is not null))
        {
            throw new InvalidOperationException($"villager {petitioner} prays but there {(lights.Count == 1 ? "is 1 light" : $"are {lights.Count} lights")} for {sim.State.Demands.Count} open demand(s)");
        }

        // The lamp stands right over the petitioner: within a few radii of where they are on screen.
        var map = _main.MapRect;
        var lamp = lights.LampAt(0);
        var feet = _main.Villagers.PositionOf(petitioner) ?? throw new InvalidOperationException("the petitioner is not on the map");
        var feetOnScreen = _main.WorldToScreen(feet);
        var zoom = _main.Camera.ScreenZoom;
        var reach = (Main.TileSize * zoom) + (lights.CurrentRadius * 3);
        if (lights.Count == 1 && (lamp.DistanceTo(feetOnScreen) > reach || lamp.Y > feetOnScreen.Y))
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
    /// Pause is for looking, not answering (design-v0.2 §2.4): while time stands still every option and power button is
    /// off, Core itself refuses a command forced past the HUD and records nothing; the inspector (the facts) still works.
    /// </summary>
    private void CheckPauseIsForLooking(Spg.Core.Simulation sim)
    {
        var rail = _main.Hud.Rail;
        foreach (var demand in sim.State.Demands.Open)
        {
            var slot = rail.SlotOf(demand.Id);
            foreach (var option in demand.Options.Where(o => o.Choosable))
            {
                if (slot >= 0 && rail.CanPress(slot, option.Id))
                {
                    throw new InvalidOperationException($"while paused the '{option.Label}' button of card {slot} can still be pressed");
                }
            }
        }

        if (!_main.Hud.PowersHeld)
        {
            throw new InvalidOperationException("while paused a power or law button can still be pressed");
        }

        var blessings = sim.State.Log.Count(TownActionKinds.Bless);
        sim.State.DivinePower = sim.Config.DivinePower.Max;
        sim.IssueWhilePaused(new Spg.Core.Commands.BlessCommand(sim.Layout.Plaza));
        if (sim.State.Log.Count(TownActionKinds.Bless) != blessings || sim.PendingCommands != 0)
        {
            throw new InvalidOperationException("a Bless forced while paused was applied (or left queued)");
        }

        var who = sim.State.Villagers[0];
        _main.SelectVillager(who.Id);
        Print($"paused: {sim.State.Demands.Count} card(s) and every power held, a forced Bless refused by Core (\"{Spg.Core.Simulation.TimeStandsStill}\")");
    }

    /// <summary>
    /// The three cards v0.3 I2 adds or changes, at their longest: a trial with an accuser and a plea, a confession and a
    /// feud between the two longest names in town. Same rules as <see cref="ShowLongestDemands"/>, which replaces them.
    /// </summary>
    private void ShowLongestSocialDemands(Spg.Core.Simulation sim)
    {
        sim.State.Demands.Open.Clear();
        var cfg = sim.Config.Demands;
        var law = sim.Config.Laws.Definitions.OrderByDescending(d => d.Charge.Length).First();
        var people = sim.State.Villagers.OrderByDescending(v => v.FullName.Length).ToList();
        var a = people[0];
        var b = people.Skip(1).FirstOrDefault(p => !Spg.Core.World.FamilyRules.AreKin(a, p)) ?? people[1];
        var surname = sim.State.Villagers.Select(v => v.FamilyName).OrderByDescending(n => n.Length).First();
        string Fill(string template) => ReasonText.Format(template, ("name", a.FullName), ("accuser", b.FullName), ("charge", law.Charge), ("pleader", b.FullName),
            ("surnames", Surnames.Plural(surname)), ("law", law.Name));
        string Longest(IEnumerable<string> lines) => Fill(lines.OrderByDescending(l => Fill(l).Length).First());
        var tick = sim.State.Tick;
        var family = ReasonText.Format(cfg.Feud.KinName, ("name", a.FullName));
        var grudge = new CrossedGrudge(b.Id, b.FullName, a.Id, a.FullName, 0, TieCause.WitnessedTheft, HolderInA: false);
        sim.State.Demands.Open.AddRange(
        [
            new Trial
            {
                Id = 9010, CulpritId = a.Id, AccuserId = b.Id, Grudge = grudge, PleaderId = b.Id, Law = law.Id, RaisedTick = tick, ExpiresTick = tick + 100,
                Title = Fill(cfg.Trial.AccusedTitle), Speech = Longest(cfg.Trial.Speech), Plea = Fill(cfg.Trial.PleaText),
                Options =
                [
                    new DemandOption(Trial.PunishOption, cfg.Trial.PunishLabel, sim.Config.DivinePower.SmiteCost, IsDefault: false, Choosable: true),
                    new DemandOption(Trial.PardonOption, cfg.Trial.PardonLabel, 0, IsDefault: false, Choosable: true),
                    new DemandOption(Trial.TownOption, cfg.Trial.TownLabel, 0, IsDefault: true, Choosable: true),
                ],
            },
            new Confession
            {
                Id = 9011, ConfessorId = b.Id, RaisedTick = tick, ExpiresTick = tick + 100,
                Title = Fill(cfg.Confession.Title), Speech = Longest(cfg.Confession.Speech),
                Options =
                [
                    new DemandOption(Confession.AbsolveOption, cfg.Confession.AbsolveLabel, 0, IsDefault: false, Choosable: true),
                    new DemandOption(Confession.PunishOption, cfg.Confession.PunishLabel, sim.Config.DivinePower.SmiteCost, IsDefault: false, Choosable: true),
                    new DemandOption(Confession.PenanceOption, cfg.Confession.PenanceLabel, 0, IsDefault: true, Choosable: true),
                ],
            },
            new Feud
            {
                Id = 9012, AId = a.Id, BId = b.Id, AName = family, BName = family, RaisedTick = tick, ExpiresTick = tick + 100,
                Grudges = [grudge],
                Title = ReasonText.Format(cfg.Feud.Title, ("a", family), ("b", family)), Speech = Longest(cfg.Feud.Speech),
                Options =
                [
                    new DemandOption(Feud.SideAOption, Fill(cfg.Feud.SideLabel), 0, IsDefault: false, Choosable: true),
                    new DemandOption(Feud.SideBOption, Fill(cfg.Feud.SideLabel), 0, IsDefault: false, Choosable: true),
                    new DemandOption(Feud.PeaceOption, cfg.Feud.PeaceLabel, sim.Config.DivinePower.BlessCost, IsDefault: false, Choosable: true),
                    new DemandOption(Feud.FightOption, string.Empty, 0, IsDefault: true, Choosable: false),
                ],
            },
        ]);
        _main.SelectVillager(a.Id);
    }

    /// <summary>The ringleader's and the prophet's cards with the longest name, act and speech.</summary>
    private static void ShowLongestRoleDemands(Spg.Core.Simulation sim)
    {
        sim.State.Demands.Open.Clear();
        var cfg = sim.Config.Demands;
        var who = sim.State.Villagers.OrderByDescending(v => v.FullName.Length).First();
        var law = sim.Config.Laws.Definitions.OrderByDescending(d => d.Charge.Length).First();
        var names = sim.Config.Names; // the longest name there can be, not only the longest in this town
        var name = $"{names.Female.Concat(names.Male).MaxBy(n => n.Length)} {names.Family.MaxBy(n => n.Length)}";
        string Fill(string template) => ReasonText.Format(template, ("name", name), ("act", law.Charge));
        string Longest(IEnumerable<string> lines) => Fill(lines.OrderByDescending(l => l.Length).First());
        var tick = sim.State.Tick;
        sim.State.Demands.Open.AddRange(
        [
            new Ringleader
            {
                Id = 9020, LeaderId = who.Id, RaisedTick = tick, ExpiresTick = tick + 100,
                Title = Fill(cfg.Ringleader.Title), Speech = Longest(cfg.Ringleader.Speech),
                Options =
                [
                    new DemandOption(Ringleader.SmiteOption, cfg.Ringleader.SmiteLabel, sim.Config.DivinePower.SmiteCost, IsDefault: false, Choosable: true),
                    new DemandOption(Ringleader.InspireOption, cfg.Ringleader.InspireLabel, sim.Config.DivinePower.InspireOneCost, IsDefault: false, Choosable: true),
                    new DemandOption(Ringleader.BurnOutOption, cfg.Ringleader.BurnOutLabel, 0, IsDefault: true, Choosable: true),
                ],
            },
            new Prophecy
            {
                Id = 9021, ProphetId = who.Id, Law = law.Id, Forbids = true, RaisedTick = tick, ExpiresTick = tick + 100,
                Title = Fill(cfg.Prophet.ForbidsTitle), Speech = Longest(cfg.Prophet.Speech),
                Options =
                [
                    new DemandOption(Prophecy.ConfirmOption, cfg.Prophet.ConfirmLabel, 0, IsDefault: false, Choosable: true),
                    new DemandOption(Prophecy.DenounceOption, cfg.Prophet.DenounceLabel, 0, IsDefault: false, Choosable: true),
                    new DemandOption(Prophecy.StandOption, cfg.Prophet.StandLabel, 0, IsDefault: true, Choosable: true),
                ],
            },
        ]);
    }

    /// <summary>Shift + Bless blesses the selected villager alone, and the button says so while Shift is held.</summary>
    private bool StepOnePower(Spg.Core.Simulation sim)
    {
        if (_oneFrame < 0)
        {
            _oneFrame = _frame;
            sim.State.DivinePower = sim.Config.DivinePower.Max;
            _main.Session.On<Spg.Core.Events.BlessingGiven>(e => _blessedOne = e.VillagerId);
            _main.Villagers.Select(sim.State.Villagers[0].Id);
            Input.ParseInputEvent(new InputEventKey { Keycode = KeyBindings.One, Pressed = true });
            Input.ParseInputEvent(new InputEventKey { Keycode = KeyBindings.Bless, ShiftPressed = true, Pressed = true });
            return false;
        }

        if (_frame < _oneFrame + 3 || _blessedOne is null)
        {
            return _frame > _oneFrame + 120 ? throw new InvalidOperationException("Shift + Bless blessed nobody") : false;
        }

        var label = _main.Hud.BlessButton.Text;
        Input.ParseInputEvent(new InputEventKey { Keycode = KeyBindings.Bless, Pressed = false });
        Input.ParseInputEvent(new InputEventKey { Keycode = KeyBindings.One, Pressed = false });
        if (_blessedOne != _main.Villagers.SelectedId || !label.StartsWith("Bless one", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Shift + Bless blessed villager {_blessedOne}, not {_main.Villagers.SelectedId}; the button says \"{label}\"");
        }

        Print($"{KeyBindings.Name(KeyBindings.One)} + {KeyBindings.Name(KeyBindings.Bless)} blessed villager {_blessedOne} alone (button: \"{label}\"); waiting for a prayer");
        return true;
    }

    /// <summary>The feud card's deciding fact – whose grudge is the oldest – is in the inspector of the villager Find leads to.</summary>
    private void CheckFeudInspector(Spg.Core.Simulation sim)
    {
        var feud = sim.State.Demands.All<Feud>().Single();
        var first = feud.Grudges[0];
        var expected = $"First, year 1: {first.HolderName} ({feud.BName}) against {first.TargetName} (saw them steal)";
        var text = _main.Hud.InspectorText;

        // In a town this small the two may be close kin, and then they belong to neither family.
        var related = Spg.Core.World.FamilyRules.AreKin(sim.Context.FindVillager(feud.AId)!, sim.Context.FindVillager(feud.BId)!);
        if (!related && !text.Contains(expected, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"the inspector lacks \"{expected}\":\n{text}");
        }

        if (!text.Contains("Accuser: ", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"the inspector does not name the accuser:\n{text}");
        }

        // What decides the open trial comes before anything else: with every law on, only the first lines show without scrolling.
        var laws = text.IndexOf("When accused: ", StringComparison.Ordinal);
        if (laws < 0 || laws > text.IndexOf("Accuser: ", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"the breaks of the accused are not right under the name:\n{text}");
        }

        Print($"the new cards show all their text; the inspector names the accuser{(related ? string.Empty : " and the feud's first grudge")}");
    }

    /// <summary>
    /// Fills the three slots with the longest texts the config can produce – a repeal prayer, a trial and strangers, with
    /// the longest law name, villager name, speech and count – while time stands still, so the rail is checked at its
    /// worst, not only for whatever the seed happens to raise. The demands are put straight into the state (nothing
    /// ticks while they are there) and taken out again before THE RESET.
    /// </summary>
    private void ShowLongestDemands(Spg.Core.Simulation sim)
    {
        sim.State.Demands.Open.Clear();
        var cfg = sim.Config.Demands;
        var law = sim.Config.Laws.Definitions.OrderByDescending(d => d.Name.Length).First();
        var who = sim.State.Villagers.OrderByDescending(v => v.FullName.Length).First();
        string Fill(string template) => ReasonText.Format(template, ("name", who.FullName), ("law", law.Name), ("count", cfg.Strangers.MaxCount),
            ("hunger", 100), ("happiness", 100), ("residents", 10), ("capacity", 10));
        string Longest(IEnumerable<string> lines) => Fill(lines.OrderByDescending(l => Fill(l).Length).First());
        var tick = sim.State.Tick;
        var repeal = cfg.Prayer.Repeal;
        _longDemands.Add(new Petition
        {
            Id = 9000, Kind = PetitionKind.Repeal, VillagerId = who.Id, Law = law.Id, RaisedTick = tick, ExpiresTick = tick + 100,
            Title = Fill(repeal.Title), Speech = Longest(repeal.Need.Speech.Concat(repeal.Whim.Speech)), Detail = Fill(repeal.Need.Detail),
            Options =
            [
                new DemandOption(Petition.GrantOption, cfg.Prayer.GrantLabel, 0, IsDefault: false, Choosable: true),
                new DemandOption(Petition.UnansweredOption, string.Empty, 0, IsDefault: true, Choosable: false),
            ],
        });
        _longDemands.Add(new Trial
        {
            Id = 9001, CulpritId = who.Id, Law = law.Id, RaisedTick = tick, ExpiresTick = tick + 100,
            Title = Fill(cfg.Trial.Title), Speech = Longest(cfg.Trial.Speech),
            Options =
            [
                new DemandOption(Trial.PunishOption, cfg.Trial.PunishLabel, sim.Config.DivinePower.SmiteCost, IsDefault: false, Choosable: true),
                new DemandOption(Trial.PardonOption, cfg.Trial.PardonLabel, 0, IsDefault: false, Choosable: true),
                new DemandOption(Trial.TownOption, cfg.Trial.TownLabel, 0, IsDefault: true, Choosable: true),
            ],
        });
        _longDemands.Add(new Strangers
        {
            Id = 9002, Count = cfg.Strangers.MaxCount, RaisedTick = tick, ExpiresTick = tick + 100,
            Title = Fill(cfg.Strangers.Title), Speech = Longest(cfg.Strangers.Speech),
            Options =
            [
                new DemandOption(Strangers.WelcomeOption, cfg.Strangers.WelcomeLabel, 0, IsDefault: false, Choosable: true),
                new DemandOption(Strangers.TurnAwayOption, cfg.Strangers.TurnAwayLabel, 0, IsDefault: false, Choosable: true),
                new DemandOption(Strangers.TownOption, cfg.Strangers.TownLabel, 0, IsDefault: true, Choosable: true),
            ],
        });
        sim.State.Demands.Open.AddRange(_longDemands);
    }

    /// <summary>
    /// Emotes (D93): no balloon over a villager the crowd cap hides (one over a drawn villager is shown); 50 triggers in
    /// one frame never exceed the budget and the kept ones are the most important; the pool never grows past its size.
    /// </summary>
    private void CheckEmotes()
    {
        var emotes = _main.Emotes;
        var villagers = _main.Villagers;
        var hidden = villagers.All.FirstOrDefault(w => w.Hidden);
        var drawn = villagers.All.FirstOrDefault(w => villagers.IsDrawn(w) && emotes.View.HasPoint(w.Position));
        if (hidden is null || drawn is null)
        {
            throw new InvalidOperationException($"with a crowd cap of 1 there is {(hidden is null ? "nobody hidden" : "nobody drawn on screen")}");
        }

        emotes.Clear();
        emotes.Trigger(EmoteKind.Alert, hidden.Id);
        emotes.Trigger(EmoteKind.Alert, drawn.Id);
        emotes.Refresh();
        var targets = Enumerable.Range(0, emotes.ShownCount).Select(i => emotes.Shown(i).Target).ToList();
        if (targets.Contains(hidden.Id) || !targets.Contains(drawn.Id))
        {
            throw new InvalidOperationException($"balloons shown over [{string.Join(", ", targets)}]: hidden villager {hidden.Id} must not have one, drawn villager {drawn.Id} must");
        }

        var real = emotes.Anchors;
        emotes.Anchors = new GridAnchors(emotes.View.Position, Main.TileSize);
        emotes.Clear();
        for (var i = 0; i < GridAnchors.Count; i++)
        {
            emotes.Trigger(EmoteKinds.All[i % EmoteKinds.All.Count], GridAnchors.FirstId + i);
        }

        emotes.Refresh();
        var shown = Enumerable.Range(0, emotes.ShownCount).Select(emotes.Shown).ToList();
        var shownIds = shown.Select(e => e.Target).ToHashSet();
        var alerts = shown.Count(e => e.Kind == EmoteKind.Alert);
        // "!" beyond EmoteLayer.MaxAlerts are dropped however important (F1).
        var droppedBest = Enumerable.Range(0, GridAnchors.Count).Where(i => !shownIds.Contains(GridAnchors.FirstId + i) && EmoteKinds.All[i % EmoteKinds.All.Count] != EmoteKind.Alert)
            .Select(i => EmoteKinds.Priority(EmoteKinds.All[i % EmoteKinds.All.Count])).DefaultIfEmpty(0).Max();
        var keptWorst = shown.Select(e => e.Priority).DefaultIfEmpty(0).Min();
        if (emotes.ShownCount != emotes.Budget || droppedBest > keptWorst || alerts > EmoteLayer.MaxAlerts)
        {
            throw new InvalidOperationException($"{GridAnchors.Count} triggers: {emotes.ShownCount} shown (budget {emotes.Budget}), worst kept priority {keptWorst}, best dropped {droppedBest}");
        }

        for (var i = 0; i < 500; i++)
        {
            emotes.Trigger(EmoteKinds.All[i % EmoteKinds.All.Count], 20_000 + i);
        }

        if (emotes.Active > EmoteLayer.PoolSize || emotes.Peak > EmoteLayer.PoolSize)
        {
            throw new InvalidOperationException($"the emote pool holds {emotes.Active} (peak {emotes.Peak}) of {EmoteLayer.PoolSize}");
        }

        var kinds = string.Join(" ", shown.GroupBy(e => e.Kind).Select(g => $"{g.Key}×{g.Count()}"));
        emotes.Anchors = real;
        emotes.Clear();
        Print($"emotes: none over a villager hidden by the crowd cap; {GridAnchors.Count} triggers in one frame → {shown.Count} shown (budget {emotes.Budget}: {kinds}), worst kept priority {keptWorst} ≥ best dropped {droppedBest}; 500 more keep the pool at {EmoteLayer.PoolSize}");
    }

    /// <summary>
    /// Selects someone with family and gives them a friend, a grudge and a loss (test-only state, undone in
    /// <see cref="CheckTies"/>; grudges come with I2), and publishes what Core publishes for chatter and mourning.
    /// </summary>
    private void StartTies(Spg.Core.Simulation sim)
    {
        var people = sim.State.Villagers;
        // Any two others will do: in this small town nearly everyone is family, and only the wiring is under test.
        var v = people.First(p => p.HomeId is not null && people.Any(o => o.Id != p.Id && Spg.Core.World.FamilyRules.AreKin(p, o)));
        var others = people.Where(o => o.Id != v.Id).Take(2).ToList();
        _tied = v;
        _tiesBefore = v.Ties;
        _griefsBefore = v.Griefs;
        v.Ties =
        [
            new Tie(others[0].Id, TieKind.Friend, 1, 0, TieCause.Plaza),
            new Tie(others[1].Id, TieKind.Grudge, 1, 0, TieCause.WitnessedTheft),
        ];
        v.Griefs = [new Grief(-1, "Old Smoke", Bond.Child, 0, long.MaxValue)];
        _main.Villagers.Select(v.Id);
        _main.Emotes.Clear();
        sim.Context.Publish(new Spg.Core.Events.FriendsChatted(sim.State.Tick, others[0].Id, others[1].Id));
        var chatting = _main.Emotes.KindOf(others[0].Id) == EmoteKind.Music && _main.Emotes.KindOf(others[1].Id) == EmoteKind.Music;
        sim.Context.Publish(new Spg.Core.Events.DeathMourned(sim.State.Tick, -1, "Old Smoke", [v.Id, others[0].Id]));
        CheckStoryBalloons(sim, others);
        if (!chatting || _main.Emotes.KindOf(v.Id) != EmoteKind.Sad || _main.Emotes.KindOf(others[0].Id) != EmoteKind.Sad || !_main.Emotes.HasHouseEmote(v.HomeId!.Value))
        {
            throw new InvalidOperationException($"chatter shows music over both friends: {chatting}; mourners show {_main.Emotes.KindOf(v.Id)} and {_main.Emotes.KindOf(others[0].Id)}, their house {_main.Emotes.HasHouseEmote(v.HomeId!.Value)}");
        }
    }

    /// <summary>People walk at about 3 tiles a second, never above 5 even in a hurry, ease in and out, and finish a trip before the next (F1).</summary>
    private void CheckGait()
    {
        const float frame = 1 / 60f;
        var tile = Main.TileSize;
        var tops = new List<float>();
        for (var id = 1; id <= 40; id++)
        {
            var w = new Walker { Id = id, Sex = Sex.Female, Hair = 0, Clothes = 0 };
            Gait.Place(w, Vector2.Zero, Activity.Idle);
            w.Called = id % 2 == 0;
            w.Stay = w.Called ? 5 : 0;
            w.Target = w.Wanted = new Vector2(12 * tile, 0);
            var (top, first, last) = (0f, -1f, 0f);
            for (var i = 0; i < 600 && w.Position != w.Target; i++)
            {
                var from = w.Position;
                Gait.Step(w, frame, 0, tile);
                last = from.DistanceTo(w.Position) / tile / frame;
                first = first < 0 ? last : first;
                top = Math.Max(top, last);
                Gait.Want(w, i == 60 ? new Vector2(0, 9 * tile) : w.Wanted, Activity.Idle); // Core has them elsewhere already
            }

            if (w.Position != new Vector2(12 * tile, 0) || top > 5 || first > top / 2 || last > top / 2)
            {
                throw new InvalidOperationException($"walker {id}: ended at {w.Position / tile} tiles, top {top:0.0}, first {first:0.0}, last {last:0.0} tiles/s");
            }

            tops.Add(top);
        }

        Print($"40 walkers over 12 tiles: top speeds {tops.Min():0.0}–{tops.Max():0.0} tiles/s, easing in and out, each trip finished before the next");
    }

    /// <summary>
    /// B02: dust shows only between two people who stand within two tiles of it. Two who are 15 tiles apart meet first; two
    /// who are too far apart to meet in time raise none.
    /// </summary>
    private void CheckFights(Spg.Core.Simulation sim)
    {
        var people = _main.Villagers;
        var (a, b) = (sim.State.Villagers[0], sim.State.Villagers[1]);
        var tiles = (a.Tile, b.Tile);
        var puffs = new List<(float A, float B)>();
        void Puff(Vector2 at) => puffs.Add((people.PositionOf(a.Id)!.Value.DistanceTo(at) / Main.TileSize, people.PositionOf(b.Id)!.Value.DistanceTo(at) / Main.TileSize));
        void Wait()
        {
            const float frame = 1 / 30f;
            var hoursPerFrame = frame * (float)_main.HoursPerSecondAt1x;
            for (var hours = 0f; hours < 40; hours += hoursPerFrame)
            {
                people.Walk(frame, hoursPerFrame);
            }
        }

        Wait(); // the balloons' check began a fight too
        _main.Fx.Scuffled += Puff;
        foreach (var (apart, expected) in (ReadOnlySpan<(int, int)>)[(15, 1), (90, 0)])
        {
            (a.Tile, b.Tile) = (new TilePos(0, 5), new TilePos(apart, 5));
            people.AtOnce = true;
            people.Sync(sim); // they stand where Core has them
            people.AtOnce = false;
            puffs.Clear();
            sim.Context.Publish(new Spg.Core.Events.Quarrelled(sim.State.Tick, a.Id, b.Id, Fight: true));
            people.Sync(sim);
            Wait();
            if (puffs.Count != expected || puffs.Any(p => p.A > Meetings.TogetherTiles || p.B > Meetings.TogetherTiles))
            {
                throw new InvalidOperationException($"a fight {apart} tiles apart raised {puffs.Count} puff(s), expected {expected}: {string.Join(", ", puffs.Select(p => $"{p.A:0.0} and {p.B:0.0} tiles from the two"))}");
            }

            Print($"a fight {apart} tiles apart: {(expected == 0 ? "no dust, they can't meet in time" : $"dust {puffs[0].A:0.0} and {puffs[0].B:0.0} tiles from the two, once they met")}");
        }

        _main.Fx.Scuffled -= Puff;
        (a.Tile, b.Tile) = tiles;
        people.Sync(sim);
    }

    /// <summary>Strangers stand by the road while their card is open, those let in come from there, the rest walk off; an answer puts a heart over its subject (F1).</summary>
    private void CheckAnswers(Spg.Core.Simulation sim)
    {
        var visitors = _main.Villagers.Visitors;
        var demands = sim.State.Demands;
        var gate = new Strangers { Id = demands.TakeId(), Count = 5 };
        demands.Add(gate);
        _main.Villagers.Sync(sim);
        var waiting = visitors.Waiting(gate.Id);
        var outside = visitors.All.Where(w => w.Card == gate.Id).All(w => w.Position.X < 0 && w.Target.X < 0);
        var from = visitors.Arrive(invited: true);
        demands.Remove(gate);
        _main.Villagers.Sync(sim);
        var leaving = visitors.All.Count(w => w.Card == gate.Id && w.Leaving);
        if (waiting != 5 || !outside || from.X >= 0 || leaving != 4)
        {
            throw new InvalidOperationException($"5 strangers: {waiting} wait, outside the valley {outside}, one let in starts at {from}, {leaving} walk off");
        }

        var subject = _tied!.Id;
        var confession = new Confession { Id = demands.TakeId(), ConfessorId = subject };
        demands.Add(confession);
        sim.Context.Publish(new Spg.Core.Events.DemandRaised(sim.State.Tick, confession.Id, confession.KindId, subject, string.Empty, string.Empty));
        demands.Remove(confession);
        _main.Emotes.Clear();
        sim.Context.Publish(new Spg.Core.Events.DemandAnswered(sim.State.Tick, confession.Id, confession.KindId, Confession.AbsolveOption, DemandJudgment.Neutral, string.Empty));
        _main.Answers.AfterTicks();
        if (_main.Emotes.KindOf(subject) != EmoteKind.Heart || !_main.Villagers.IsDrawn(subject))
        {
            throw new InvalidOperationException($"an absolved confessor shows {_main.Emotes.KindOf(subject)?.ToString() ?? "nothing"} (drawn: {_main.Villagers.IsDrawn(subject)})");
        }

        _main.Emotes.Clear();
        Print("5 strangers wait by the road while their card is open; one is let in from there, 4 walk off; an absolved confessor shows a heart at once");
    }

    /// <summary>"!" over witnesses (never a crowd of them), "…" from teller to listener, anger over both who quarrel.</summary>
    private void CheckStoryBalloons(Spg.Core.Simulation sim, List<Villager> others)
    {
        var emotes = _main.Emotes;
        var (a, b) = (others[0].Id, others[1].Id);
        var tick = sim.State.Tick;
        emotes.Clear();
        sim.Context.Publish(new Spg.Core.Events.ActWitnessed(tick, -1, sim.State.Villagers.Select(p => p.Id).ToList()));
        _main.Villagers.Sync(sim); // they are called to the scene at the end of the hour
        var witnesses = sim.State.Villagers.Count(p => emotes.KindOf(p.Id) == EmoteKind.Alert);
        emotes.Clear();
        sim.Context.Publish(new Spg.Core.Events.TaleSpread(tick, TaleKind.Death, -1, "Old Smoke", [new Telling(a, b)]));
        var told = emotes.KindOf(b) == EmoteKind.Gossip;
        emotes.Clear();
        sim.Context.Publish(new Spg.Core.Events.Quarrelled(tick, a, b, Fight: true));
        _main.Villagers.Sync(sim);
        var angry = emotes.KindOf(a) == EmoteKind.Anger && emotes.KindOf(b) == EmoteKind.Anger;
        emotes.Clear();
        sim.Context.Publish(new Spg.Core.Events.DeathMourned(tick, -1, "Old Smoke", [_tied!.Id, a]));
        if (witnesses != Math.Min(sim.State.Population, EmoteTriggers.WitnessesShown) || !told || !angry)
        {
            throw new InvalidOperationException($"{witnesses} of {sim.State.Population} witnesses show \"!\", gossip shows \"…\": {told}, a fight shows anger: {angry}");
        }

        Print($"{witnesses} witness(es) with \"!\", \"…\" on its way to a friend, anger over two who fight");
    }

    /// <summary>The selected villager's lines (one per friend and grudge), the marks of close relatives and the inspector's Ties section.</summary>
    private void CheckTies(Spg.Core.Simulation sim)
    {
        var v = _tied!;
        var lines = _main.TieLines.Lines;
        var kin = sim.State.Villagers.Count(o => o.Id != v.Id && Spg.Core.World.FamilyRules.AreKin(v, o));
        int Of(Color colour) => lines.Count(l => l.Colour == colour);
        if (Of(Palette.TieFriend) != 1 || Of(Palette.TieGrudge) != 1 || _main.TieLines.Family.Count != kin || lines.Count != 2)
        {
            throw new InvalidOperationException($"tie lines: {Of(Palette.TieFriend)} friend, {Of(Palette.TieGrudge)} grudge, {_main.TieLines.Family.Count} family; expected 1, 1, {kin}");
        }

        var text = _main.Hud.InspectorText;
        string[] expected =
        [
            $"Friends: {sim.Context.FindVillager(v.Ties[0].OtherId)!.FullName}",
            $"Grudge: {sim.Context.FindVillager(v.Ties[1].OtherId)!.FullName} (saw them steal, year 1)",
            "Mourning: Old Smoke (child)",
        ];
        if (expected.FirstOrDefault(e => !text.Contains(e, StringComparison.Ordinal)) is { } missing)
        {
            throw new InvalidOperationException($"the inspector's Ties section lacks \"{missing}\":\n{text}");
        }

        CheckLabelsFit("1280×720 with a full Ties section");
        v.Ties = _tiesBefore;
        v.Griefs = _griefsBefore;
        _main.Emotes.Clear();
        _main.Villagers.Select(null);
        Print($"ties: 1 friend, 1 grudge and {kin} family mark(s) for the selected villager, the inspector names them and who is mourned; chatter shows music, mourning sad over people and house");
    }

    /// <summary>While paused: a smite, a bless, an inspire and a house on fire start; their state is remembered.</summary>
    private void StartFxFreeze(Spg.Core.Simulation sim)
    {
        if (_main.Speed != 0 || _main.TurboTicksPerFrame != 0)
        {
            throw new InvalidOperationException("the freeze check needs the game paused");
        }

        var used = sim.State.Houses.Select(h => h.Tile).Append(sim.State.Construction?.Tile ?? new Spg.Core.Model.TilePos(-9, -9)).ToHashSet();
        _firePlot = sim.Layout.HousePlots.First(p => !used.Contains(p));
        _fireTick = sim.State.Tick;
        var map = new TileMapping(Main.TileSize, _main.Catalog.TilePixels);
        var plaza = map.Centre(sim.Layout.Plaza);
        _main.ShowHouseBurned(_firePlot, _fireTick); // what Core's HouseBurned shows
        _main.Fx.Smite(plaza);
        _main.Fx.Bless(plaza, 4 * Main.TileSize);
        _main.Fx.Inspire(plaza, 5 * Main.TileSize);
        _frozenPrint = _main.Fx.Fingerprint;
    }

    /// <summary>Three paused frames later nothing has moved, aged or appeared.</summary>
    private void CheckFxFrozen()
    {
        var fx = _main.Fx;
        if (fx.ActiveParticles == 0 || fx.ActiveBursts < 3 || !fx.Fingerprint.Equals(_frozenPrint) || _main.Clock.Delta != 0)
        {
            throw new InvalidOperationException($"paused, effects changed: {fx.ActiveParticles} particles, {fx.ActiveBursts} bursts, fingerprint {_frozenPrint:0.###} → {fx.Fingerprint:0.###}, clock delta {_main.Clock.Delta}");
        }

        Print($"paused: {fx.ActiveParticles} particles and {fx.ActiveBursts} bursts (smite, bless, inspire) stay exactly as they were for 3 frames");
    }

    /// <summary>The fire burned while the house showed burning, and once its trace hours passed (at 4×) nothing of it is left.</summary>
    private void CheckFireEnded(Spg.Core.Simulation sim)
    {
        var fx = _main.Fx;
        var left = fx.ParticlesOf(_firePlot);
        if (!_sawFire || !_movedAfterPause || left != 0 || fx.ActiveBursts != 0)
        {
            throw new InvalidOperationException($"fire on {_firePlot}: seen {_sawFire}, effects moved after the pause {_movedAfterPause}, {left} particles left, {fx.ActiveBursts} bursts left after {_main.Clock.Now - _fireTick:0.#} game hours");
        }

        Print($"fire on plot {_firePlot}: flames while it burned, none of its fire or smoke left {_main.Clock.Now - _fireTick:0.#} game hours later at 4× (trace {FxLayer.FireTraceHours} h); pool peak {fx.PeakParticles}/{fx.Capacity}");
    }

    /// <summary>The SmokeTest's 50 villagers who exist only for the emote layer, on a grid 1.5 tiles apart.</summary>
    private sealed class GridAnchors(Vector2 origin, float tile) : IEmoteAnchors
    {
        public const int FirstId = 10_000;
        public const int Count = 50;

        public bool TryVillagerHead(int villagerId, out Vector2 head)
        {
            var k = villagerId - FirstId;
            head = origin + new Vector2((2 + (k % 10 * 1.5f)) * tile, (3 + (k / 10 * 1.5f)) * tile);
            return k is >= 0 and < Count;
        }

        public bool TryHouseTop(int houseId, out Vector2 top)
        {
            top = default;
            return false;
        }
    }

    /// <summary>The marker key pressed while paused is in the log, with a feed line saying so.</summary>
    private void CheckMarker()
    {
        var log = _main.Playtest.Log ?? throw new InvalidOperationException("no playtest log");
        if (!log.Records.OfType<MarkerRecord>().Any(m => m.Marker == PlaytestNames.MarkTooMuch && m.Speed == 0))
        {
            throw new InvalidOperationException($"key {KeyBindings.Name(KeyBindings.MarkTooMuch)} while paused left no 'too much' marker in the log");
        }

        if (_main.Hud.Feed.Latest != "Marked: too much")
        {
            throw new InvalidOperationException($"the feed says '{_main.Hud.Feed.Latest}' after the marker, expected 'Marked: too much'");
        }

        Print($"key {KeyBindings.Name(KeyBindings.MarkTooMuch)} while paused: 'too much' marker in the log, \"Marked: too much\" in the feed");
    }

    /// <summary>
    /// After the Verdict: the questions sit beside it (never over it) with every word inside the 1280×720 canvas, the
    /// run's log parses with its header, cards and end, the summary is next to it, and saved answers land in the log.
    /// </summary>
    private void CheckPlaytestFiles()
    {
        var panel = _main.Playtest.EndPanel;
        CheckFailedSaves(panel);
        if (panel.PanelRect.Intersects(_main.Verdict.PanelRect) || !panel.ShowsAllText())
        {
            throw new InvalidOperationException($"the playtest panel {panel.PanelRect} covers the Verdict {_main.Verdict.PanelRect} or cuts its text");
        }

        var path = _main.Playtest.LastJsonPath ?? throw new InvalidOperationException("no playtest log was written");
        var log = PlaytestLog.FromJson(System.IO.File.ReadAllText(path));
        var end = log.Records.OfType<RunEndedRecord>().SingleOrDefault() ?? throw new InvalidOperationException("the log has no RunEnded");
        if (log.Header.Seed != 42 || log.Header.ConfigHashes.Count != 4 || !log.Records.OfType<CardShownRecord>().Any() || end.Reason != PlaytestNames.EndReset
            || end.Title != _main.Verdict.Current?.Title || !log.Records.OfType<MarkerRecord>().Any())
        {
            throw new InvalidOperationException($"the playtest log {path} lacks its header, a card, the marker or the end (reason {end.Reason}, title {end.Title})");
        }

        var md = System.IO.Path.ChangeExtension(path, ".md");
        if (!System.IO.File.Exists(md) || !System.IO.File.ReadAllText(md).Contains("## 1. Seconds per card", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"no summary next to the log ({md})");
        }

        panel.Choose(4, null, 2, "smoke note");
        panel.Save();
        var answers = PlaytestLog.FromJson(System.IO.File.ReadAllText(path)).Records.OfType<EndAnswersRecord>().SingleOrDefault();
        if (answers is not { ThreeCards: 4, Checking: null, Timeouts: 2, Note: "smoke note" })
        {
            throw new InvalidOperationException("the saved answers are not in the log");
        }

        Print($"playtest log written after the Verdict: {log.Records.Count} records, {log.Records.OfType<CardShownRecord>().Count()} cards shown; " +
              $"questions beside the Verdict ({panel.PanelRect.Size.X:0}×{panel.PanelRect.Size.Y:0} px at x {panel.PanelRect.Position.X:0}), answers saved");
    }

    /// <summary>A file stood where the folder goes when the Verdict appeared: the panel must not claim the log or the answers were saved.</summary>
    private void CheckFailedSaves(PlaytestEndPanel panel)
    {
        var atVerdict = panel.Says.Files;
        var fits = panel.ShowsAllText();
        panel.Save();
        var (status, files) = panel.Says;
        if (!atVerdict.StartsWith("Could not save", StringComparison.Ordinal) || !status.StartsWith("Could not save", StringComparison.Ordinal)
            || !files.StartsWith("Could not save", StringComparison.Ordinal) || !fits || !panel.ShowsAllText() || _main.Playtest.LastJsonPath is not null)
        {
            throw new InvalidOperationException($"the playtest log could not be written, but the panel says \"{atVerdict}\", then \"{status}\" and \"{files}\"");
        }

        ClearPlaytestFolder();
        panel.Save();
        (status, files) = panel.Says;
        if (!status.StartsWith("Saved.", StringComparison.Ordinal) || files.Contains("Could not", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"the playtest log was written on the second try, but the panel says \"{status}\" and \"{files}\"");
        }

        Print("a playtest log that can't be written says \"Could not save\", at the Verdict and on Save; the next Save works");
    }

    private static void ClearPlaytestFolder()
    {
        var dir = ProjectSettings.GlobalizePath(PlaytestFolder);
        if (System.IO.File.Exists(dir))
        {
            System.IO.File.Delete(dir); // CheckFailedSaves' blocker
        }

        if (System.IO.Directory.Exists(dir))
        {
            System.IO.Directory.Delete(dir, recursive: true);
        }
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

    /// <summary>
    /// The project theme is the pixel UI theme and every control takes its boxes and fonts from it: no box from
    /// Godot's default theme, no box made in code (StyleBoxFlat), no font but KenPixel and the prose font (D94).
    /// </summary>
    private void CheckTheme()
    {
        var theme = UiTheme.Current;
        if (ThemeDB.GetProjectTheme() is not { } project || project.ResourcePath != UiTheme.ProjectThemePath || !UiTheme.Installed || project.GetStylebox("panel", "PanelContainer").GetInstanceId() != theme.GetStylebox("panel", "PanelContainer").GetInstanceId())
        {
            throw new InvalidOperationException($"the project theme is not {UiTheme.ProjectThemePath} with {UiTheme.ThemePath} merged in");
        }

        // B01 (D97): the theme Godot loads at startup – before the first import – must not depend on imported files.
        var stub = Godot.FileAccess.GetFileAsString(UiTheme.ProjectThemePath);
        if ((string)ProjectSettings.GetSetting("gui/theme/custom") != UiTheme.ProjectThemePath || stub.Contains("ext_resource", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"gui/theme/custom must name the dependency-free {UiTheme.ProjectThemePath} (a fresh clone's first import fails otherwise)");
        }

        var fallback = ThemeDB.GetDefaultTheme();
        var fonts = new[] { UiTheme.PixelFont.GetInstanceId(), UiTheme.ProseFont.GetInstanceId() };
        int controls = 0, boxes = 0, labels = 0;
        foreach (var control in Walk<Control>(_main))
        {
            controls++;
            var (type, names) = control switch
            {
                CheckButton => ("CheckButton", new[] { "normal", "hover", "pressed", "disabled" }),
                Button => ("Button", new[] { "normal", "hover", "pressed", "disabled" }),
                ProgressBar => ("ProgressBar", new[] { "background", "fill" }),
                VScrollBar => ("VScrollBar", new[] { "scroll", "grabber" }),
                PanelContainer => ("PanelContainer", new[] { "panel" }),
                Panel => ("Panel", new[] { "panel" }),
                _ => (string.Empty, Array.Empty<string>()),
            };
            foreach (var name in names)
            {
                var box = control.GetThemeStylebox(name);
                if (box is null or StyleBoxFlat || box.GetInstanceId() == fallback.GetStylebox(name, type).GetInstanceId())
                {
                    throw new InvalidOperationException($"{control.GetPath()} ({type}) draws its '{name}' box from outside the pixel theme ({box?.GetClass() ?? "none"})");
                }

                boxes++;
            }

            if (control is Label label)
            {
                labels++;
                if (!fonts.Contains(label.GetThemeFont("font").GetInstanceId()))
                {
                    throw new InvalidOperationException($"{label.GetPath()} uses a font that is neither KenPixel nor the prose font");
                }
            }
        }

        Print($"theme: {UiTheme.ThemePath} is merged into the dependency-free project theme; {controls} controls, {boxes} boxes and {labels} labels all come from it (no default-theme stragglers)");
    }

    /// <summary>Paused, so laws, powers and card options are disabled: each must look it (own box, dimmer text or icon).</summary>
    private void CheckDisabledLook()
    {
        var disabled = Walk<BaseButton>(_main).Where(b => b.IsVisibleInTree() && b.Disabled).ToList();
        if (disabled.Count < 6)
        {
            throw new InvalidOperationException($"paused, only {disabled.Count} buttons are disabled (expected laws, powers and card options)");
        }

        foreach (var button in disabled)
        {
            var box = button is CheckButton // a toggle shows it by its icon, not its row
                || button.GetThemeStylebox("disabled").GetInstanceId() != button.GetThemeStylebox("normal").GetInstanceId();
            var text = button.GetThemeColor("font_disabled_color");
            var dimmer = text.A < button.GetThemeColor("font_color").A - 0.1f || Math.Abs(text.Luminance - button.GetThemeColor("font_color").Luminance) > 0.2f;
            var icon = button is not CheckButton check
                || check.GetThemeIcon("unchecked_disabled").GetInstanceId() != check.GetThemeIcon("unchecked").GetInstanceId();
            if (!box || !dimmer || !icon)
            {
                throw new InvalidOperationException($"disabled {button.GetPath()} does not look disabled (own box {box}, dimmer text {dimmer}, own icon {icon})");
            }
        }

        Print($"{disabled.Count} disabled buttons (paused) each have dimmer text and their own box (toggles: their own icon)");
    }

    /// <summary>
    /// Every visible label shows its whole text: as wide as its text (or wrapping), every line shown, inside the screen
    /// and inside its panel. Run with the longest demand texts bound, at 1280×720 and at 1920×1080.
    /// </summary>
    private void CheckLabelsFit(string where)
    {
        var screen = GetViewport().GetVisibleRect().Grow(0.5f);
        var count = 0;
        foreach (var label in Walk<Label>(_main))
        {
            if (!label.IsVisibleInTree() || string.IsNullOrEmpty(label.Text))
            {
                continue;
            }

            count++;
            var rect = label.GetGlobalRect();
            var wraps = label.AutowrapMode != TextServer.AutowrapMode.Off;
            var cut = (!wraps && rect.Size.X + 0.5f < label.GetMinimumSize().X) || label.GetVisibleLineCount() < label.GetLineCount();
            var scroll = Ancestor<ScrollContainer>(label);
            var outside = scroll is null ? !screen.Encloses(rect) : rect.End.X > scroll.GetGlobalRect().End.X + 0.5f;
            var panel = Ancestor<PanelContainer>(label);
            var outsidePanel = panel is not null && scroll is null && !panel.GetGlobalRect().Grow(0.5f).Encloses(rect);
            if (cut || outside || outsidePanel)
            {
                throw new InvalidOperationException($"at {where} label {label.GetPath()} \"{label.Text}\" is cut off or out of place ({rect}, needs {label.GetMinimumSize()}, cut {cut}, off screen {outside}, out of its panel {outsidePanel})");
            }
        }

        var legend = _main.Hud.Legend;
        if (legend.Expanded && Legend.LabelLeft + legend.WidestLabel > legend.Size.X)
        {
            throw new InvalidOperationException($"at {where} the legend's widest label needs {Legend.LabelLeft + legend.WidestLabel:0} px of {legend.Size.X:0}");
        }

        Print($"at {where} all {count} visible labels show their whole text inside their panels and the screen");
    }

    /// <summary>The top bar holds its widest possible texts (lost town, long counts, good harvest) in 1280 px.</summary>
    private void CheckLongestTopBar(Spg.Core.Simulation sim)
    {
        var width = _main.Hud.WidestTopBar(sim.Config.Presentation.SeasonNames);
        if (width > 1280)
        {
            throw new InvalidOperationException($"with its longest texts (\"{Hud.LostText}\") the top bar needs {width:0} px of 1280");
        }

        Print($"top bar with its longest texts (town lost, five-digit food, good harvest): {width:0} px of 1280");
    }

    /// <summary>The dim line under an active law stays one line, even in a town of hundreds (F1).</summary>
    private void CheckLawLinesFit(Spg.Core.Simulation sim)
    {
        // Said from the good side, from the same facts (D134).
        var (some, none) = (Hud.LawLine("Less theft.", 12, 74), Hud.LawLine("Less theft.", 0, 74));
        if (some != "Less theft. 62 of 74 kept it this year." || none != "Less theft. Everyone kept it this year.")
        {
            throw new InvalidOperationException($"a law line must say who kept the law: \"{some}\", \"{none}\"");
        }

        var (widest, room) = (0f, 0f);
        foreach (var law in sim.Config.Laws.Definitions)
        {
            var label = _main.Hud.LawLineOf(law.Id);
            if (label.Visible != sim.State.IsLawActive(law.Id))
            {
                throw new InvalidOperationException($"the line under {law.Name} is shown: {label.Visible}, the law is active: {!label.Visible}");
            }

            room = label.GetParentControl().Size.X;
            foreach (var line in new[] { Hud.LawLine(law.Benefit, 0, 888), Hud.LawLine(law.Benefit, 111, 999) }) // "888 of 999"
            {
                widest = Math.Max(widest, label.GetThemeFont("font").GetStringSize(line, HorizontalAlignment.Left, -1, label.GetThemeFontSize("font_size")).X);
            }
        }

        if (widest > room)
        {
            throw new InvalidOperationException($"the line under a law needs {widest:0} px of {room:0}");
        }

        Print($"the lines under the laws fit: {widest:0} px of {room:0}");
    }

    /// <summary>The valley first, then the lines one by one, and under 12 seconds even with the longest Verdict (F1).</summary>
    private void CheckEnding()
    {
        var screen = _main.Verdict;
        var longest = VerdictScreen.TotalSeconds(_main.Sim.Config.Verdict!.MaxReasons + 2, Main.VerdictFadeSeconds);
        var grows = _verdictSteps.Zip(_verdictSteps.Skip(1)).All(p => p.Second >= p.First);
        if (longest >= 12 || !_verdictSteps.Contains(-1) || !_verdictSteps.Contains(0) || !grows || screen.LinesShown != screen.LineCount || screen.Current!.Against.Length == 0 || screen.Current.For.Length == 0)
        {
            throw new InvalidOperationException($"the ending: up to {longest:0.0} s, lines shown per frame {string.Join(" ", _verdictSteps)}, at the end {screen.LinesShown} of {screen.LineCount}");
        }

        Print($"the ending: the empty valley, then {screen.LineCount} lines one by one, then the outcome – at most {longest:0.0} s; \"{screen.Current.Against}\" \"{screen.Current.For}\"");
    }

    /// <summary>
    /// The Verdict at its longest: the five longest reasons verdict.json can give, one per criterion as the Verdict picks
    /// them, with three-digit numbers and the longest law, title and closing lines (D136).
    /// </summary>
    private void ShowLongestVerdict(Spg.Core.Simulation sim)
    {
        var config = sim.Config.Verdict!;
        var law = sim.Config.Laws.Definitions.MaxBy(d => d.VerdictPhrase.Length)!.VerdictPhrase;
        string Fill(string template) => ReasonText.Format(
            template, ("count", 888), ("total", 888), ("innocent", 888), ("right", 888), ("wrong", 888), ("neither", 888), ("years", 88.8), ("rate", 88.8),
            ("value", 88), ("chaos", 88), ("crime", law), ("span", config.Mercy.SpanText), ("phrase", config.Restraint.KindPhrases.Values.MaxBy(p => p.Length)!));
        var mostly = Fill(config.Restraint.DominantText);
        var reasons = new object[] { config.Restraint, config.Mercy, config.Fairness, config.Wellbeing, config.Timing, config.Listening, config.Conscience }
            .Select(c => c.GetType().GetProperties().Where(p => p.Name.EndsWith("Text", StringComparison.Ordinal)).Select(p => (string)p.GetValue(c)!)
                .Concat(c is ChoicesConfig choices ? choices.RulingTexts.Values : [])
                .Select(t => Fill(t.Replace("{mostly}", mostly, StringComparison.Ordinal))).MaxBy(t => t.Length)!)
            .OrderByDescending(t => t.Length).Take(config.MaxReasons).ToList();
        var what = config.Closing.What.Values;
        string Closing(string template, string phrase) => template.Replace("{what}", phrase, StringComparison.Ordinal);
        var longest = new Verdict(VerdictOutcome.Ambiguous, config.Titles.MaxBy(t => t.Title.Length)!.Title, 0, reasons, [])
        {
            Against = Closing(config.Closing.KeptFromWinText, what.MaxBy(w => w.Against.Length)!.Against),
            For = Closing(config.Closing.ForText, what.MaxBy(w => w.For.Length)!.For),
        };
        var summary = sim.Summary! with { PeakPopulation = 888, Births = 888, Deaths = 888, LawsBroken = 88888, DivineActs = 888 };
        _main.Verdict.Begin(longest, summary, 1000); // so slow that the ending never completes here
        _main.Verdict.Open();
    }

    private void CheckLongestVerdictFits()
    {
        var screen = _main.Verdict;
        if (screen.Current!.Reasons.Any(r => r.Contains('{')) || !GetViewport().GetVisibleRect().Encloses(screen.PanelRect))
        {
            throw new InvalidOperationException($"the longest Verdict takes {screen.PanelRect}: {string.Join(" | ", screen.Current.Reasons)}");
        }

        CheckLabelsFit("1280×720, the longest Verdict,");
        var two = screen.TextLabels.Count(l => l.GetLineCount() > 1);
        Print($"the longest Verdict fits 1280×720: panel {screen.PanelRect.Size.X:0}×{screen.PanelRect.Size.Y:0} px at y {screen.PanelRect.Position.Y:0}, {two} texts wrap");
        foreach (var reason in screen.Current.Reasons)
        {
            Print("  " + reason);
        }
    }

    /// <summary>Every Verdict title in verdict.json fits the title line in KenPixel at its size.</summary>
    private void CheckVerdictTitlesFit(Spg.Core.Simulation sim)
    {
        var config = sim.Config.Verdict ?? throw new InvalidOperationException("no verdict config");
        var titles = config.Titles.Select(t => t.Title).Append(config.WinTitle).Append(config.LoseTitle).Append(config.AmbiguousTitle);
        var font = UiTheme.PixelFont;
        var widest = titles.Select(t => t.ToUpperInvariant()).MaxBy(t => font.GetStringSize(t, HorizontalAlignment.Left, -1, VerdictScreen.TitleSize).X)!;
        var width = font.GetStringSize(widest, HorizontalAlignment.Left, -1, VerdictScreen.TitleSize).X;
        if (width > VerdictScreen.TitleWidth)
        {
            throw new InvalidOperationException($"the Verdict title \"{widest}\" needs {width:0} px of {VerdictScreen.TitleWidth}");
        }

        Print($"every Verdict title fits one line: the widest, \"{widest}\", {width:0} px of {VerdictScreen.TitleWidth}");
    }

    /// <summary>While the town is lost no chatter or love balloon shows; sleep (and grief, anger, hunger) still do (D94).</summary>
    private void CheckHushed()
    {
        var emotes = _main.Emotes;
        var villagers = _main.Villagers;
        foreach (var w in villagers.All)
        {
            villagers.Spotlight(w.Id, 1); // in a town of eight nearly everyone may be asleep indoors at this hour
        }

        var drawn = villagers.All.Where(w => villagers.IsDrawn(w) && emotes.View.HasPoint(w.Position)).Take(3).ToList();
        if (!emotes.Hushed || drawn.Count < 3)
        {
            throw new InvalidOperationException($"lost town: balloons hushed {emotes.Hushed}, {drawn.Count} villagers on screen");
        }

        emotes.Clear();
        emotes.Trigger(EmoteKind.Music, drawn[0].Id);
        emotes.Trigger(EmoteKind.Heart, drawn[1].Id);
        emotes.Trigger(EmoteKind.Sleep, drawn[2].Id);
        emotes.Refresh();
        var kinds = Enumerable.Range(0, emotes.ShownCount).Select(i => emotes.Shown(i).Kind).ToList();
        emotes.Clear();
        if (kinds.Any(EmoteKinds.IsLight) || !kinds.Contains(EmoteKind.Sleep))
        {
            throw new InvalidOperationException($"lost town shows balloons [{string.Join(", ", kinds)}]: no music or heart, but sleep");
        }

        Print("lost town: music and heart balloons stay hidden, sleep still shows");
    }

    /// <summary>A test run archives nothing: the player's user://runs holds exactly the files it held before (D94).</summary>
    private void CheckNoArchives()
    {
        var after = RunArchive.Files(RunArchive.Folder);
        if (!after.ToHashSet().SetEquals(_archivesBefore) || _main.LastArchivePath is not null)
        {
            throw new InvalidOperationException($"the test run wrote into {RunArchive.Folder}: {string.Join(", ", after.Except(_archivesBefore))}");
        }

        Print($"two Verdicts and nothing written under {RunArchive.Folder} ({after.Length} files there, as before)");
    }

    private static IEnumerable<T> Walk<T>(Node root)
        where T : Node
    {
        foreach (var child in root.GetChildren())
        {
            if (child is T match)
            {
                yield return match;
            }

            foreach (var deeper in Walk<T>(child))
            {
                yield return deeper;
            }
        }
    }

    private static T? Ancestor<T>(Node node)
        where T : Node
    {
        for (var parent = node.GetParent(); parent is not null; parent = parent.GetParent())
        {
            if (parent is T match)
            {
                return match;
            }
        }

        return null;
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

        // B04: four law letters, the "recent" dot and the scroll bar side by side, and no less room for the name than before (118 px).
        var (row, scroll) = _main.Hud.Board.Layout;
        var (lettersEnd, dotStart) = row!.LawEnds;
        if (lettersEnd > dotStart || row.GetRect().End.X > scroll.Position.X || row.NameRoom < 104)
        {
            throw new InvalidOperationException($"a board row: the letters end at {lettersEnd}, the dot begins at {dotStart}; the row ends at {row.GetRect().End.X}, the scroll bar begins at {scroll.Position.X}; {row.NameRoom} px for the name");
        }

        Print($"board row: four law letters end at {lettersEnd:0.0}, the dot begins at {dotStart:0.0}, {row.NameRoom:0} px for the name");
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

    /// <summary>
    /// B11 (D104): the window can't be made smaller than the layout's design size, 1280×720 – below it prose is
    /// downscaled with dropped pixels. Asks for 800×600 and checks the window stays at the minimum.
    /// </summary>
    private void CheckMinimumWindow()
    {
        var window = GetWindow();
        var design = new Vector2I(1280, 720);
        if (window.MinSize != design)
        {
            throw new InvalidOperationException($"the window's minimum size is {window.MinSize}, not {design}");
        }

        window.Size = new Vector2I(800, 600);
        var clamped = window.Size;
        window.Size = design;
        if (clamped.X < design.X || clamped.Y < design.Y)
        {
            throw new InvalidOperationException($"the window could be made {clamped}, smaller than {design}");
        }

        Print($"window: minimum {window.MinSize}; asking for 800×600 gives {clamped}");
    }

    /// <summary>Moves the mouse to <paramref name="at"/> (window coordinates), as a real cursor would.</summary>
    private static void Hover(Vector2 at) =>
        Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });

    /// <summary>Godot's own tooltip: a visible popup window anywhere in the tree (it hangs below the hovered control) holding a label, or null.</summary>
    private Window? FindTooltip()
    {
        foreach (var child in WalkAll<Window>(GetTree().Root))
        {
            if (child is PopupPanel { Visible: true } popup && WalkAll<Label>(popup).Any())
            {
                return popup;
            }
        }

        return null;
    }

    /// <summary>
    /// B01 (D97): tooltips are separate windows, so they must still draw from the pixel theme now that it is merged
    /// into the project theme at startup: the theme's TooltipPanel box (not Godot's default one) and a theme font.
    /// </summary>
    private void CheckTooltipTheme(Window tooltip)
    {
        var expected = _main.Hud.BlessButton.TooltipText;
        var label = WalkAll<Label>(tooltip).First();
        var box = tooltip.GetThemeStylebox("panel");
        var pixelBox = UiTheme.Box("panel", "TooltipPanel");
        if (box is null || box.GetInstanceId() != pixelBox.GetInstanceId() || box.GetInstanceId() == ThemeDB.GetDefaultTheme().GetStylebox("panel", "TooltipPanel").GetInstanceId())
        {
            throw new InvalidOperationException($"the tooltip window draws its panel from outside the pixel theme ({box?.GetClass() ?? "none"})");
        }

        var fonts = new[] { UiTheme.PixelFont.GetInstanceId(), UiTheme.ProseFont.GetInstanceId() };
        if (!fonts.Contains(label.GetThemeFont("font").GetInstanceId()) || label.GetThemeColor("font_color") != UiTheme.Current.GetColor("font_color", "TooltipLabel"))
        {
            throw new InvalidOperationException("the tooltip label does not use the pixel theme's tooltip font and colour");
        }

        if (label.Text != expected)
        {
            throw new InvalidOperationException($"the tooltip says \"{label.Text}\", Bless's tooltip is \"{expected}\"");
        }

        Print($"tooltip window (hovering Bless, frame {_frame}) draws the pixel theme's TooltipPanel box and tooltip label: \"{label.Text}\"");
    }

    /// <summary>
    /// B08: with Godot's tooltip up on Bless and the cursor not moving, flipping pause must change what the open tooltip
    /// says (running → its normal text, paused → "Time stands still…"). First waits for the tooltip with the current
    /// text, then flips pause and waits for the new text. True once seen; throws after <see cref="TooltipWaitMs"/>.
    /// </summary>
    private bool StepTooltipFollowsPause()
    {
        var bless = _main.Hud.BlessButton;
        var shown = FindTooltip() is { } tip ? WalkAll<Label>(tip).First().Text : null;
        if (!_tooltipFlipped)
        {
            if (shown is null || shown != bless.TooltipText)
            {
                ThrowIfLate("before flipping pause, the tooltip on Bless", bless.TooltipText, shown);
                return false;
            }

            _main.TogglePause();
            _hoverStartMs = Time.GetTicksMsec();
            _tooltipFlipped = true;
            return false;
        }

        var paused = _main.Speed == 0;
        var expected = bless.TooltipText;
        if (paused != expected.StartsWith(Spg.Core.Simulation.TimeStandsStill, StringComparison.Ordinal) || shown != expected)
        {
            ThrowIfLate($"after {(paused ? "pausing" : "unpausing")} with the cursor still, the tooltip on Bless", expected, shown);
            return false;
        }

        Print($"tooltip follows pause without moving the cursor ({(paused ? "paused" : "running")}): \"{shown}\"");
        return true;
    }

    private void ThrowIfLate(string what, string expected, string? shown)
    {
        if (Time.GetTicksMsec() > _hoverStartMs + TooltipWaitMs)
        {
            throw new InvalidOperationException($"{what} says \"{shown ?? "(no tooltip)"}\", expected \"{expected}\"");
        }
    }

    /// <summary>Like <see cref="Walk{T}"/>, but also through internal children (a popup's label is one).</summary>
    private static IEnumerable<T> WalkAll<T>(Node root)
        where T : Node
    {
        foreach (var child in root.GetChildren(true))
        {
            if (child is T match)
            {
                yield return match;
            }

            foreach (var deeper in WalkAll<T>(child))
            {
                yield return deeper;
            }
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
