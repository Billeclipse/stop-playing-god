using System.Reflection;
using System.Text;
using Godot;
using Spg.Core;
using Spg.Core.Commands;
using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Playtest;
using Spg.Playtest.Records;

namespace StopPlayingGod;

/// <summary>
/// The local playtest log (docs/playtest-1a.md, D88) – the only Godot script with playtest logic. It observes and
/// never acts: Core events through the session, a few presentation events (cards on the rail, Find, the inspector, the
/// hovered house, the board, speed, commands) and the marker keys, and feeds them with the moment to a pure-C#
/// <see cref="PlaytestRecorder"/>. Files go to user://playtests (local only, nothing is sent anywhere) when the Verdict
/// appears, and again after the end-of-run answers; a run quit midway is written with reason "quit". During a run
/// nothing it holds is shown – only the "REC" label says it is on. Records on events and changes, never per frame.
/// </summary>
public sealed partial class PlaytestTap : Node
{
    public const string DefaultFolder = "user://playtests";

    /// <summary>"0.3.0+aab2be8" – which build this is; the log's header and the side panel's version line both say it.</summary>
    public static readonly string Build = PlaytestFiles.BuildName(CoreInfo.Version, typeof(Simulation).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);


    private readonly Dictionary<int, Demand> _demands = new();
    private PlaytestEndPanel _panel = null!;
    private PlaytestRecorder? _recorder;
    private Simulation? _sim;
    private string _folder = DefaultFolder;
    private string _baseName = string.Empty;
    private double _wall;
    private double _unpaused;
    private int _year;
    private bool _written;

    /// <summary>The main scene this tap listens to. Set before the tap enters the tree.</summary>
    public Main Host { get; set; } = null!;

    /// <summary>Whether the next run is recorded (decided at start-up; tests may change it before starting a run).</summary>
    public bool Enabled { get; set; }

    /// <summary>The current run's log, or null when not recording (the smoke test reads it).</summary>
    public PlaytestLog? Log => _recorder?.Log;

    /// <summary>The absolute path of the last JSON log written, or null.</summary>
    public string? LastJsonPath { get; private set; }

    public PlaytestEndPanel EndPanel => _panel;

    public override void _Ready()
    {
        ProcessPriority = -10; // count this frame's time before Main ticks the simulation
        Enabled = Host.PlaytestEnabled ?? OnFromCommandLine();
        _panel = new PlaytestEndPanel { Name = "PlaytestEndPanel" };
        AddChild(_panel);
        _panel.SaveRequested += SaveAnswers;

        Host.RunStarted += OnRunStarted;
        Host.SpeedChanged += speed => _recorder?.SpeedChanged(At(), speed, OpenCount());
        Host.CommandIssued += OnCommand;
        Host.VillagerInspected += (id, how) => _recorder?.Inspected(At(), id, how);
        Host.HoveredHouseChanged += id => _recorder?.HouseHovered(At(), id);
        Host.VerdictShown += OnVerdictShown;
        Host.Hud.Rail.CardShown += OnCardShown;
        Host.Hud.Rail.CardHovered += id => _recorder?.CardHovered(At(), id);
        Host.Hud.Rail.FindPressed += id => _recorder?.FindPressed(At(), id);
        Host.Hud.BoardToggled += open => _recorder?.BoardToggled(At(), open);
    }

    public override void _Process(double delta)
    {
        if (_recorder is not { Ended: false } || _sim is null)
        {
            return;
        }

        _wall += delta;
        if (Host.Speed > 0)
        {
            _unpaused += delta;
        }

        var year = _sim.Clock.YearAt(_sim.State.Tick);
        if (year != _year)
        {
            _year = year;
            _recorder.TownSample(At(), year, _sim.State.Chaos, _sim.State.Population);
        }
    }

    /// <summary>The marker keys – they work while paused, and say in the feed that they worked.</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key || _recorder is not { Ended: false } || _sim is null || Host.IsShowingVerdict)
        {
            return;
        }

        var marker = key.Keycode switch
        {
            KeyBindings.MarkGood => PlaytestNames.MarkGood,
            KeyBindings.MarkTooMuch => PlaytestNames.MarkTooMuch,
            KeyBindings.MarkBored => PlaytestNames.MarkBored,
            _ => null,
        };
        if (marker is null)
        {
            return;
        }

        _recorder.Marker(At(), marker, _sim.State.Demands.Open.Select(d => d.KindId), _sim.State.Chaos, _sim.State.Population);
        Host.Hud.Feed.Add($"Marked: {PlaytestNames.MarkerText(marker)}", Palette.Ambiguous);
        GetViewport().SetInputAsHandled();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
        {
            FinishAsQuit();
        }
    }

    public override void _ExitTree() => FinishAsQuit();

    /// <summary>
    /// The run stops without a Verdict (the window closes, a new world replaces it): it ends as "quit" and is written.
    /// A run already ended but not yet written (quit during the fade to the Verdict) is written. Safe to call twice.
    /// </summary>
    public void FinishAsQuit()
    {
        if (_recorder is null || _sim is null)
        {
            return;
        }

        if (!_recorder.Ended)
        {
            _recorder.RunEnded(At(), PlaytestNames.EndQuit, _sim.State.TownLost, _sim.State.Tick / (double)_sim.Clock.TicksPerYear,
                _sim.State.Stats.PeakPopulation, null, null, null);
            Write();
        }
        else if (!_written)
        {
            Write();
        }
    }

    private void OnRunStarted(GameSession session)
    {
        FinishAsQuit();
        _panel.HidePanel();
        _demands.Clear();
        _recorder = null;
        _written = false;
        LastJsonPath = null;
        Host.Hud.Recording = Enabled;
        if (!Enabled)
        {
            return;
        }

        _sim = session.Simulation;
        _folder = Host.PlaytestFolder;
        _wall = 0;
        _unpaused = 0;
        _year = -1;
        var started = DateTime.Now;
        _baseName = PlaytestFiles.BaseName(started, session.Seed);
        _recorder = new PlaytestRecorder(Header(session, started));

        session.On<DemandRaised>(e => Remember(e.DemandId));
        session.On<DemandAnswered>(e => _recorder?.Answered(At(), e.DemandId, e.OptionId, Tag(e.DemandId, e.Judgment), Cost(e.DemandId, e.OptionId)));
        session.On<DemandTimedOut>(e => _recorder?.TimedOut(At(), e.DemandId, e.OptionId, Tag(e.DemandId, e.Judgment)));
        session.On<DemandDropped>(e => _recorder?.Dropped(At(), e.DemandId, DropReason(e.DemandId)));
        session.On<CommandRejected>(e => _recorder?.CommandRejected(At(), e.Command, e.Reason, Host.Speed <= 0));
        session.On<EchoFired>(e => _recorder?.EchoFired(At(), e.Kind, e.Text));
        session.On<VerdictDelivered>(OnVerdict);
    }

    private PlaytestHeader Header(GameSession session, DateTime started)
    {
        var sim = session.Simulation;
        var window = GetWindow().Size;
        return new PlaytestHeader
        {
            Build = Build,
            Seed = session.Seed,
            StartSpeed = Host.Speed,
            WindowWidth = window.X,
            WindowHeight = window.Y,
            StartedLocal = PlaytestFiles.LocalStamp(started),
            ConfigHashes = new Dictionary<string, string>
            {
                ["balance.json"] = PlaytestFiles.ShortHash(ConfigLoader.ReadResource(ConfigLoader.BalanceResource)),
                ["demands.json"] = PlaytestFiles.ShortHash(ConfigLoader.ReadResource(ConfigLoader.DemandsResource)),
                ["names.json"] = PlaytestFiles.ShortHash(ConfigLoader.ReadResource(ConfigLoader.NamesResource)),
                ["verdict.json"] = PlaytestFiles.ShortHash(ConfigLoader.ReadResource(ConfigLoader.VerdictResource)),
            },
            TicksPerSecondAt1x = Host.HoursPerSecondAt1x,
            TicksPerYear = sim.Clock.TicksPerYear,
            Speeds = sim.Config.Presentation.Speeds.ToList(),
            SpeedNames = sim.Config.Presentation.SpeedNames.ToList(),
        };
    }

    private void OnCardShown(int demandId, int slot)
    {
        if (_recorder is null || _sim is null || Remember(demandId) is not { } demand)
        {
            return;
        }

        var home = demand.SubjectId is { } subject ? _sim.Context.FindVillager(subject)?.HomeId : null;
        _recorder.CardShown(At(), demandId, demand.KindId, (demand as Petition)?.Kind.ToString(), demand.SubjectId, home, slot, OpenCount(), Host.Speed);
    }

    private void OnCommand(ICommand command)
    {
        if (_recorder is null)
        {
            return;
        }

        switch (command)
        {
            case AnswerDemandCommand answer:
                _recorder.AnswerChosen(At(), answer.DemandId);
                break;
            case BlessCommand:
                _recorder.PowerUsed(At(), "bless");
                break;
            case BlessVillagerCommand:
                _recorder.PowerUsed(At(), "bless one");
                break;
            case InspireVillagerCommand:
                _recorder.PowerUsed(At(), "inspire one");
                break;
            case SmiteCommand:
                _recorder.PowerUsed(At(), "smite");
                break;
            case InspireCommand:
                _recorder.PowerUsed(At(), "inspire");
                break;
            case SetLawCommand:
                _recorder.PowerUsed(At(), "decree");
                break;
        }
    }

    private void OnVerdict(VerdictDelivered e)
    {
        if (_recorder is null || _sim is null)
        {
            return;
        }

        var reason = e.Summary.EndReason == RunEndReason.Reset ? PlaytestNames.EndReset : PlaytestNames.EndDiedOut;
        _recorder.RunEnded(At(), reason, _sim.State.TownLost, e.Summary.Years, e.Summary.PeakPopulation, e.Verdict.Outcome.ToString(), e.Verdict.Title,
            e.Verdict.Criteria.Select(c => new CriterionScore(c.CriterionId, Math.Round(c.Score, 3), c.Weight)));
    }

    /// <summary>The Verdict is on screen: only now is the summary written and the questions shown.</summary>
    private void OnVerdictShown()
    {
        if (_recorder is not { Ended: true })
        {
            return;
        }

        _panel.ShowFor(FolderPath(), _baseName + ".json / .md", saved: Write());
    }

    private bool SaveAnswers(int? threeCards, int? checking, int? timeouts, string note)
    {
        if (_recorder is null)
        {
            return false;
        }

        _recorder.SetAnswers(At(), threeCards, checking, timeouts, note);
        return Write();
    }

    /// <summary>Writes the log and its summary next to each other, each through a temp file and a rename. False (with a warning) if that failed.</summary>
    private bool Write()
    {
        if (_recorder is null)
        {
            return false;
        }

        try
        {
            var dir = FolderPath();
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, _baseName);
            var summary = PlaytestAnalyzer.AnalyzeRun(_recorder.Log, _baseName + ".json");
            WriteAtomically(path + ".json", _recorder.Log.ToJson());
            WriteAtomically(path + ".md", PlaytestMarkdown.Render(summary));
            _written = true;
            LastJsonPath = path + ".json";
            GD.Print($"Playtest log: {LastJsonPath} (summary: {path}.md)");
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not write the playtest log to {_folder}: {ex.Message}");
            return false;
        }
    }

    private static void WriteAtomically(string path, string text)
    {
        var temp = path + ".tmp";
        File.WriteAllText(temp, text, new UTF8Encoding(false));
        File.Move(temp, path, overwrite: true);
    }

    private Demand? Remember(int demandId)
    {
        if (_sim?.State.Demands.Find<Demand>(demandId) is { } demand)
        {
            _demands[demandId] = demand;
            return demand;
        }

        return _demands.GetValueOrDefault(demandId);
    }

    /// <summary>A prayer's tag is need / whim, every other kind's its Conscience judgment. Recorded, never shown.</summary>
    private string Tag(int demandId, DemandJudgment judgment) =>
        PlaytestNames.Tag(judgment.ToString(), _demands.GetValueOrDefault(demandId) is Petition p ? p.Deserved : null);

    private double Cost(int demandId, string optionId) => _demands.GetValueOrDefault(demandId)?.Option(optionId)?.Cost ?? 0;

    private string DropReason(int demandId)
    {
        if (_sim is null)
        {
            return "dropped";
        }

        if (_sim.State.RunEnded || _sim.State.TownLost)
        {
            return "the god can no longer answer";
        }

        return _demands.GetValueOrDefault(demandId)?.SubjectId is { } subject && _sim.Context.FindVillager(subject) is null ? "subject gone" : "moot";
    }

    /// <summary>The log folder as the OS writes it (on Windows: %APPDATA%\Godotpp_userdata\STOP PLAYING GOD!\playtests).</summary>
    private string FolderPath() => Path.GetFullPath(ProjectSettings.GlobalizePath(_folder));

    private int OpenCount() => _sim?.State.Demands.Count ?? 0;

    private PlaytestTime At() => new(_sim?.State.Tick ?? 0, _wall, _unpaused);

    /// <summary>
    /// Off unless this launch passed <c>--playtest-log</c> (among Godot's arguments or after "--"); <c>ui.cfg</c> plays no
    /// part (B03, D102).
    /// </summary>
    public static bool OnFromCommandLine() =>
        PlaytestSwitch.IsOn(OS.GetCmdlineArgs().Concat(OS.GetCmdlineUserArgs()).ToArray());
}
