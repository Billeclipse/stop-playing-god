using System.Globalization;
using Spg.Playtest.Analysis;
using Spg.Playtest.Records;

namespace Spg.Playtest;

/// <summary>
/// Turns playtest logs into the numbers the 1a playtest asks for (<see cref="PlaytestRunSummary"/>). Pure and
/// deterministic: the same log always gives the same summary. The one definition that matters most lives here –
/// a <b>check</b> of a card is a Find for it, inspecting its subject, or hovering its subject's house, between the card
/// appearing and its answer or timeout (a subject already in the inspector when the card appears counts as checked
/// then). Strangers have no subject and their facts are always on the top bar, so their checks are "not measurable".
/// </summary>
public static class PlaytestAnalyzer
{
    /// <summary>An answer this soon after the card appeared had no time for a check.</summary>
    public const double QuickSeconds = 2;

    /// <summary>Load is measured from this real minute on (the opening has no cards by design).</summary>
    public const double LoadFromMinute = 3;

    /// <summary>What followed a marker is counted over this many real seconds.</summary>
    public const double MarkerWindowSeconds = 20;

    public const string NeverHovered = "never hovered";
    public const string HoveredNotChecked = "hovered, not checked";
    public const string CheckedNotAnswered = "checked, not answered";
    public const string HoveredNotMeasurable = "hovered (check not measurable)";

    private static readonly string[] KindOrder = [PlaytestNames.Prayer, PlaytestNames.Trial, PlaytestNames.Strangers, PlaytestNames.Confession, PlaytestNames.Feud, PlaytestNames.Ringleader, PlaytestNames.Prophet];

    /// <summary>Analyses several runs (e.g. a folder of logs), keeping their order.</summary>
    public static PlaytestSummary Analyze(IEnumerable<(string Source, PlaytestLog Log)> logs) =>
        new(logs.Select(l => AnalyzeRun(l.Log, l.Source)).ToList());

    /// <summary>Analyses one run.</summary>
    public static PlaytestRunSummary AnalyzeRun(PlaytestLog log, string source = "")
    {
        ArgumentNullException.ThrowIfNull(log);
        var walk = new Walk(log);
        walk.Run();
        var cards = walk.Cards;
        var header = log.Header;
        var kinds = cards.Select(c => c.Shown.Kind).Distinct().OrderBy(KindRank).ThenBy(k => k, StringComparer.Ordinal).ToList();
        var answered = cards.Where(c => c.Answer is not null).ToList();
        var timing = Timing("all", answered);
        var timedOut = cards.Where(c => c.Timeout is not null).ToList();
        var notReached = timedOut.Count(c => Class(c) == NeverHovered);

        return new PlaytestRunSummary
        {
            Source = source,
            Header = header,
            End = walk.End,
            RealMinutes = Math.Round(walk.EndWall / 60, 2),
            Shown = kinds.Select(k => new KeyValuePair<string, int>(k, cards.Count(c => c.Shown.Kind == k))).ToList(),
            Timing = timing,
            TimingByKind = kinds.Select(k => Timing(k, answered.Where(c => c.Shown.Kind == k))).ToList(),
            TimingBySpeed = answered.Select(c => c.Shown.Speed).Distinct().OrderBy(s => s)
                .Select(s => Timing(header.SpeedName(s), answered.Where(c => c.Shown.Speed == s))).ToList(),
            Prediction = Predict(header, walk, timing, cards.Count, timedOut.Count, notReached),
            Checks = kinds.Select(k => Checks(k, answered.Where(c => c.Shown.Kind == k).ToList())).ToList(),
            QuickAnswers = answered.Count(c => c.Answer!.Wall - c.Shown.Wall <= QuickSeconds),
            Answered = answered.Count,
            Timeouts = kinds.Select(k => Timeouts(k, cards.Where(c => c.Shown.Kind == k).ToList())).ToList(),
            TimeoutDetails = timedOut.Select(c => new TimeoutDetail(c.Timeout!.Wall, c.Shown.DemandId, c.Shown.Kind, Class(c), c.OpenAtTimeout,
                header.SpeedName(c.SpeedAtTimeout))).ToList(),
            Load = Load(walk),
            Pause = new PauseSummary(walk.Pauses.Count, Math.Round(walk.Pauses.Sum(p => p.Seconds), 1), Percentiles.Of(walk.Pauses.Select(p => p.Seconds))?.Median,
                walk.Pauses.Count == 0 ? null : walk.Pauses.Count(p => p.CardsOpen > 0) / (double)walk.Pauses.Count,
                walk.Rejected.Where(r => r.Paused).GroupBy(r => r.Command).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
                    .Select(g => new KeyValuePair<string, int>(g.Key, g.Count())).ToList()),
            SpeedTimes = walk.SpeedSeconds.OrderBy(kv => kv.Key).Select(kv => new SpeedTime(header.SpeedName(kv.Key), Math.Round(kv.Value, 1))).ToList(),
            Markers = walk.Markers.Select(m => new MarkerMoment(m.Wall, m.Marker, m.OpenKinds, m.Chaos, m.Population,
                answered.Count(c => c.Answer!.Wall > m.Wall && c.Answer.Wall <= m.Wall + MarkerWindowSeconds),
                timedOut.Count(c => c.Timeout!.Wall > m.Wall && c.Timeout.Wall <= m.Wall + MarkerWindowSeconds))).ToList(),
            Echoes = walk.Echoes.Select(e => new EchoMoment(e.Wall, e.Kind, e.Text)).ToList(),
            Minutes = Minutes(walk, header),
            Answers = log.Records.OfType<EndAnswersRecord>().LastOrDefault(),
        };
    }

    /// <summary>Why a timed-out card timed out (see the class constants).</summary>
    private static string Class(Card card)
    {
        if (!card.Measurable)
        {
            return card.HoveredAt is null ? NeverHovered : HoveredNotMeasurable;
        }

        return card.FirstCheck is not null ? CheckedNotAnswered : card.HoveredAt is not null ? HoveredNotChecked : NeverHovered;
    }

    private static int KindRank(string kind)
    {
        var i = Array.IndexOf(KindOrder, kind);
        return i < 0 ? KindOrder.Length : i;
    }

    private static TimingStats Timing(string label, IEnumerable<Card> answered)
    {
        var list = answered.ToList();
        return new TimingStats(label, list.Count, Percentiles.Of(list.Select(c => c.Answer!.Wall - c.Shown.Wall)),
            Percentiles.Of(list.Select(c => c.Answer!.Unpaused - c.Shown.Unpaused)));
    }

    private static PlaytestPrediction? Predict(PlaytestHeader header, Walk walk, TimingStats timing, int shown, int timedOut, int notReached)
    {
        if (timing.Unpaused is not { } unpaused)
        {
            return null;
        }

        var running = walk.SpeedSeconds.Where(kv => kv.Key > 0).OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).ToList();
        var speed = running.Count > 0 ? running[0].Key : header.StartSpeed;
        var latency = Math.Round(unpaused.Median, 1);
        var command = string.Create(CultureInfo.InvariantCulture,
            $"dotnet run --project tools/Spg.SimRunner -- --report pressure --seed {header.Seed} --seeds 1 --latency {latency:0.0}");
        return new PlaytestPrediction(header.SpeedName(speed), speed, latency, command,
            shown == 0 ? 0 : notReached / (double)shown, shown == 0 ? 0 : timedOut / (double)shown);
    }

    private static KindChecks Checks(string kind, List<Card> answered)
    {
        var measurable = kind != PlaytestNames.Strangers;
        var checkedCards = answered.Where(c => c.FirstCheck is not null).ToList();
        var notChecked = answered.Where(c => c.FirstCheck is null).ToList();
        return new KindChecks(kind, measurable, answered.Count, checkedCards.Count,
            checkedCards.Count(c => IsRight(c.Answer!.Tag)), checkedCards.Count(c => IsWrong(c.Answer!.Tag)),
            notChecked.Count(c => IsRight(c.Answer!.Tag)), notChecked.Count(c => IsWrong(c.Answer!.Tag)),
            Percentiles.Of(checkedCards.Select(c => c.Answer!.Unpaused - c.FirstCheck!.Value.Unpaused)));
    }

    /// <summary>A right ruling, or a granted real need.</summary>
    private static bool IsRight(string tag) => tag is PlaytestNames.Right or PlaytestNames.Need;

    /// <summary>A wrong ruling, or a granted whim.</summary>
    private static bool IsWrong(string tag) => tag is PlaytestNames.Wrong or PlaytestNames.Whim;

    private static KindTimeouts Timeouts(string kind, List<Card> cards)
    {
        var timedOut = cards.Where(c => c.Timeout is not null).ToList();
        return new KindTimeouts(kind, kind != PlaytestNames.Strangers, cards.Count, timedOut.Count,
            timedOut.Count(c => Class(c) == NeverHovered),
            timedOut.Count(c => Class(c) is HoveredNotChecked or HoveredNotMeasurable),
            timedOut.Count(c => Class(c) == CheckedNotAnswered));
    }

    private static LoadSummary Load(Walk walk)
    {
        var counted = walk.LoadSeconds.Sum();
        var shares = walk.LoadSeconds.Select(s => counted <= 0 ? 0 : s / counted).ToArray();
        var raisedByMinute = walk.Cards.GroupBy(c => Minute(c.Shown.Wall)).ToDictionary(g => g.Key, g => g.Count());
        if (raisedByMinute.Count == 0)
        {
            return new LoadSummary(LoadFromMinute, Math.Round(counted, 1), shares, null, 0, 0, 0);
        }

        var busiest = raisedByMinute.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).First().Key;
        return new LoadSummary(LoadFromMinute, Math.Round(counted, 1), shares, busiest, raisedByMinute[busiest],
            walk.Cards.Count(c => c.Answer is { } a && Minute(a.Wall) == busiest),
            walk.Cards.Count(c => c.Timeout is { } t && Minute(t.Wall) == busiest));
    }

    private static List<MinuteRow> Minutes(Walk walk, PlaytestHeader header)
    {
        var rows = new List<MinuteRow>();
        var count = Math.Max(1, (int)Math.Ceiling(walk.EndWall / 60));
        for (var m = 0; m < count; m++)
        {
            var endOfMinute = (m + 1) * 60.0;
            var speed = header.StartSpeed;
            foreach (var (wall, value) in walk.SpeedChanges)
            {
                if (wall < endOfMinute)
                {
                    speed = value;
                }
            }

            double? chaos = null;
            foreach (var (wall, value) in walk.ChaosSamples)
            {
                if (wall < endOfMinute)
                {
                    chaos = value;
                }
            }

            rows.Add(new MinuteRow(m,
                walk.Cards.Count(c => Minute(c.Shown.Wall) == m),
                walk.Cards.Count(c => c.Answer is { } a && Minute(a.Wall) == m),
                walk.Cards.Count(c => c.Timeout is { } t && Minute(t.Wall) == m),
                walk.Markers.Count(k => Minute(k.Wall) == m),
                header.SpeedName(speed),
                chaos));
        }

        return rows;
    }

    private static int Minute(double wall) => (int)Math.Floor(wall / 60);

    /// <summary>One card's life: shown, maybe hovered and checked, then answered, timed out or dropped.</summary>
    private sealed class Card(CardShownRecord shown)
    {
        public CardShownRecord Shown { get; } = shown;

        public bool Measurable => Shown.Kind != PlaytestNames.Strangers;

        public double? HoveredAt { get; set; }

        public PlaytestTime? FirstCheck { get; private set; }

        public AnsweredRecord? Answer { get; set; }

        public TimedOutRecord? Timeout { get; set; }

        public int OpenAtTimeout { get; set; }

        public double SpeedAtTimeout { get; set; }

        public void Check(PlaytestTime at) => FirstCheck ??= at;
    }

    /// <summary>A pause: how long, and how many cards were open when it began.</summary>
    private readonly record struct Pause(double Seconds, int CardsOpen);

    /// <summary>
    /// One pass over the records in time order (the click time of an answer can precede records written before it
    /// landed). Tracks what is open, selected, hovered and the speed, and accumulates time per load and per speed.
    /// </summary>
    private sealed class Walk(PlaytestLog log)
    {
        private readonly Dictionary<int, Card> _byId = new();
        private readonly List<Card> _open = new();
        private int? _selected;
        private int? _house;
        private double _speed = log.Header.StartSpeed;
        private double _speedSince;
        private double _pauseStart;
        private int _pauseOpen;
        private double _loadSince;

        public List<Card> Cards { get; } = new();

        public RunEndedRecord? End { get; private set; }

        public double EndWall { get; private set; }

        public double[] LoadSeconds { get; } = new double[4];

        public Dictionary<double, double> SpeedSeconds { get; } = new();

        public List<(double Wall, double Speed)> SpeedChanges { get; } = new();

        public List<(double Wall, double Chaos)> ChaosSamples { get; } = new();

        public List<Pause> Pauses { get; } = new();

        public List<CommandRejectedRecord> Rejected { get; } = new();

        public List<MarkerRecord> Markers { get; } = new();

        public List<EchoFiredRecord> Echoes { get; } = new();

        public void Run()
        {
            var ordered = log.Records.Where(r => r is not EndAnswersRecord).Select((r, i) => (r, i))
                .OrderBy(x => x.r.Wall).ThenBy(x => x.i).Select(x => x.r).ToList();
            End = ordered.OfType<RunEndedRecord>().FirstOrDefault();
            EndWall = End?.Wall ?? (ordered.Count > 0 ? ordered[^1].Wall : 0);
            _loadSince = LoadFromMinute * 60;
            if (_speed <= 0)
            {
                _pauseStart = 0;
            }

            foreach (var record in ordered)
            {
                Apply(record);
            }

            AccumulateLoad(EndWall);
            AccumulateSpeed(EndWall);
            if (_speed <= 0)
            {
                Pauses.Add(new Pause(EndWall - _pauseStart, _pauseOpen));
            }
        }

        private void Apply(PlaytestRecord record)
        {
            switch (record)
            {
                case CardShownRecord shown:
                    var card = new Card(shown);
                    Cards.Add(card);
                    _byId[shown.DemandId] = card;
                    if (shown.SubjectId is { } subject && subject == _selected)
                    {
                        card.Check(shown.At);
                    }

                    if (shown.SubjectHouseId is { } house && house == _house)
                    {
                        card.Check(shown.At);
                    }

                    AccumulateLoad(shown.Wall);
                    _open.Add(card);
                    break;
                case CardHoveredRecord hovered when _byId.TryGetValue(hovered.DemandId, out var c):
                    c.HoveredAt ??= hovered.Wall;
                    break;
                case FindPressedRecord find when _byId.TryGetValue(find.DemandId, out var c) && _open.Contains(c):
                    c.Check(find.At);
                    break;
                case InspectedRecord inspected:
                    _selected = inspected.VillagerId;
                    foreach (var open in _open)
                    {
                        if (open.Shown.SubjectId is { } s && s == inspected.VillagerId)
                        {
                            open.Check(inspected.At);
                        }
                    }

                    break;
                case HouseHoveredRecord hover:
                    _house = hover.HouseId;
                    foreach (var open in _open)
                    {
                        if (open.Shown.SubjectHouseId is { } h && h == hover.HouseId)
                        {
                            open.Check(hover.At);
                        }
                    }

                    break;
                case AnsweredRecord answer when _byId.TryGetValue(answer.DemandId, out var c):
                    c.Answer = answer;
                    Close(c, answer.Wall);
                    break;
                case TimedOutRecord timeout when _byId.TryGetValue(timeout.DemandId, out var c):
                    c.Timeout = timeout;
                    c.OpenAtTimeout = _open.Count;
                    c.SpeedAtTimeout = _speed;
                    Close(c, timeout.Wall);
                    break;
                case DroppedRecord dropped when _byId.TryGetValue(dropped.DemandId, out var c):
                    Close(c, dropped.Wall);
                    break;
                case SpeedChangedRecord change:
                    ChangeSpeed(change);
                    break;
                case CommandRejectedRecord rejected:
                    Rejected.Add(rejected);
                    break;
                case MarkerRecord marker:
                    Markers.Add(marker);
                    ChaosSamples.Add((marker.Wall, marker.Chaos));
                    break;
                case TownSampleRecord sample:
                    ChaosSamples.Add((sample.Wall, sample.Chaos));
                    break;
                case EchoFiredRecord echo:
                    Echoes.Add(echo);
                    break;
            }
        }

        private void Close(Card card, double wall)
        {
            if (_open.Contains(card))
            {
                AccumulateLoad(wall); // the time until now still had this card open
                _open.Remove(card);
            }
        }

        private void ChangeSpeed(SpeedChangedRecord change)
        {
            AccumulateSpeed(change.Wall);
            if (change.Speed <= 0 && _speed > 0)
            {
                _pauseStart = change.Wall;
                _pauseOpen = _open.Count;
            }
            else if (change.Speed > 0 && _speed <= 0)
            {
                Pauses.Add(new Pause(change.Wall - _pauseStart, _pauseOpen));
            }

            _speed = change.Speed;
            SpeedChanges.Add((change.Wall, change.Speed));
        }

        private void AccumulateSpeed(double wall)
        {
            SpeedSeconds[_speed] = SpeedSeconds.GetValueOrDefault(_speed) + Math.Max(0, wall - _speedSince);
            _speedSince = Math.Max(_speedSince, wall);
        }

        /// <summary>Adds the time since the last change to the bucket of the cards open until now (from minute 3 on).</summary>
        private void AccumulateLoad(double wall)
        {
            if (wall > _loadSince)
            {
                LoadSeconds[Math.Min(_open.Count, LoadSeconds.Length - 1)] += wall - _loadSince;
                _loadSince = wall;
            }
        }
    }
}
