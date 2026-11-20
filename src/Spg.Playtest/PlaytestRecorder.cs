using Spg.Playtest.Records;

namespace Spg.Playtest;

/// <summary>
/// Builds a <see cref="PlaytestLog"/> from plain method calls – one per thing the host saw. It never reads a clock and
/// knows nothing of Godot or Core: the host passes the moment (<see cref="PlaytestTime"/>) and plain values into every
/// call, so a scripted call sequence always gives the same log. It only observes: nothing here can change a run.
/// Duplicates the host may send are folded here (a card is hovered once, the same house or speed twice is one record),
/// so the host can call on every change without bookkeeping. After <see cref="RunEnded"/> only the end-of-run answers
/// are still taken.
/// </summary>
public sealed class PlaytestRecorder
{
    private readonly HashSet<int> _hovered = new();
    private readonly Dictionary<int, PlaytestTime> _decided = new();
    private int? _house;
    private double _speed;

    public PlaytestRecorder(PlaytestHeader header)
    {
        ArgumentNullException.ThrowIfNull(header);
        Log = new PlaytestLog { Header = header };
        _speed = header.StartSpeed;
    }

    public PlaytestLog Log { get; }

    /// <summary>True once <see cref="RunEnded"/> has been recorded.</summary>
    public bool Ended { get; private set; }

    public void CardShown(PlaytestTime at, int demandId, string kind, string? prayerKind, int? subjectId, int? subjectHouseId, int slot, int cardsOpen, double speed) =>
        Add(new CardShownRecord
        {
            Tick = at.Tick, Wall = W(at), Unpaused = U(at), DemandId = demandId, Kind = kind, PrayerKind = prayerKind, SubjectId = subjectId,
            SubjectHouseId = subjectHouseId, Slot = slot, CardsOpen = cardsOpen, Speed = speed,
        });

    /// <summary>The mouse is over a card; only the first time per card is recorded.</summary>
    public void CardHovered(PlaytestTime at, int demandId)
    {
        if (!Ended && _hovered.Add(demandId))
        {
            Add(new CardHoveredRecord { Tick = at.Tick, Wall = W(at), Unpaused = U(at), DemandId = demandId });
        }
    }

    public void FindPressed(PlaytestTime at, int demandId) =>
        Add(new FindPressedRecord { Tick = at.Tick, Wall = W(at), Unpaused = U(at), DemandId = demandId });

    /// <summary>The inspector now shows <paramref name="villagerId"/> (null: deselected).</summary>
    public void Inspected(PlaytestTime at, int? villagerId, string how) =>
        Add(new InspectedRecord { Tick = at.Tick, Wall = W(at), Unpaused = U(at), VillagerId = villagerId, How = how });

    /// <summary>The house under the mouse (null: none). Only changes are recorded.</summary>
    public void HouseHovered(PlaytestTime at, int? houseId)
    {
        if (Ended || houseId == _house)
        {
            return;
        }

        _house = houseId;
        Add(new HouseHoveredRecord { Tick = at.Tick, Wall = W(at), Unpaused = U(at), HouseId = houseId });
    }

    public void BoardToggled(PlaytestTime at, bool open) =>
        Add(new BoardToggledRecord { Tick = at.Tick, Wall = W(at), Unpaused = U(at), Open = open });

    /// <summary>
    /// The player clicked an option. Nothing is recorded yet: the answer lands on the next tick (<see cref="Answered"/>),
    /// and the record then carries this moment – when the player decided.
    /// </summary>
    public void AnswerChosen(PlaytestTime at, int demandId)
    {
        if (!Ended)
        {
            _decided[demandId] = new PlaytestTime(at.Tick, W(at), U(at));
        }
    }

    /// <summary>An answer landed. Stamped with the click from <see cref="AnswerChosen"/> if there was one, else now.</summary>
    public void Answered(PlaytestTime at, int demandId, string optionId, string tag, double cost)
    {
        var decided = _decided.Remove(demandId, out var click) ? click : at;
        Add(new AnsweredRecord
        {
            Tick = decided.Tick, Wall = W(decided), Unpaused = U(decided), DemandId = demandId, OptionId = optionId, Tag = tag, Cost = cost,
            LandedTick = at.Tick,
        });
    }

    public void TimedOut(PlaytestTime at, int demandId, string optionId, string tag)
    {
        _decided.Remove(demandId);
        Add(new TimedOutRecord { Tick = at.Tick, Wall = W(at), Unpaused = U(at), DemandId = demandId, OptionId = optionId, Tag = tag });
    }

    public void Dropped(PlaytestTime at, int demandId, string reason)
    {
        _decided.Remove(demandId);
        Add(new DroppedRecord { Tick = at.Tick, Wall = W(at), Unpaused = U(at), DemandId = demandId, Reason = reason });
    }

    /// <summary>
    /// Core refused a command. A refused answer forgets the pending clicks: Core does not say which card it was for, and
    /// a click that did not land is not a decision.
    /// </summary>
    public void CommandRejected(PlaytestTime at, string command, string reason, bool paused)
    {
        if (command is "AnswerDemandCommand" or "GrantPetitionCommand")
        {
            _decided.Clear();
        }

        Add(new CommandRejectedRecord { Tick = at.Tick, Wall = W(at), Unpaused = U(at), Command = command, Reason = reason, Paused = paused });
    }

    /// <summary>The chosen speed is now <paramref name="speed"/> (0 = paused). Only changes are recorded.</summary>
    public void SpeedChanged(PlaytestTime at, double speed, int cardsOpen)
    {
        if (Ended || Math.Abs(speed - _speed) < 1e-9)
        {
            return;
        }

        Add(new SpeedChangedRecord { Tick = at.Tick, Wall = W(at), Unpaused = U(at), Speed = speed, PreviousSpeed = _speed, CardsOpen = cardsOpen });
        _speed = speed;
    }

    public void PowerUsed(PlaytestTime at, string power) =>
        Add(new PowerUsedRecord { Tick = at.Tick, Wall = W(at), Unpaused = U(at), Power = power });

    public void EchoFired(PlaytestTime at, string kind, string text) =>
        Add(new EchoFiredRecord { Tick = at.Tick, Wall = W(at), Unpaused = U(at), Kind = kind, Text = text });

    public void Marker(PlaytestTime at, string marker, IEnumerable<string> openKinds, double chaos, int population) =>
        Add(new MarkerRecord
        {
            Tick = at.Tick, Wall = W(at), Unpaused = U(at), Marker = marker, OpenKinds = openKinds.ToList(), Chaos = Math.Round(chaos, 1),
            Population = population, Speed = _speed,
        });

    public void TownSample(PlaytestTime at, int year, double chaos, int population) =>
        Add(new TownSampleRecord { Tick = at.Tick, Wall = W(at), Unpaused = U(at), Year = year, Chaos = Math.Round(chaos, 1), Population = population });

    /// <summary>The run is over (recorded once). Outcome, title and criteria are null / empty for a quit.</summary>
    public void RunEnded(PlaytestTime at, string reason, bool townLost, double years, int peakPopulation, string? outcome, string? title,
        IEnumerable<CriterionScore>? criteria)
    {
        if (Ended)
        {
            return;
        }

        Add(new RunEndedRecord
        {
            Tick = at.Tick, Wall = W(at), Unpaused = U(at), Reason = reason, TownLost = townLost, RealMinutes = Math.Round(at.Wall / 60, 2),
            Years = Math.Round(years, 2), PeakPopulation = peakPopulation, Outcome = outcome, Title = title, Criteria = criteria?.ToList() ?? new(),
        });
        Ended = true;
    }

    /// <summary>The end-of-run answers (each 1–5 or null = skipped). Replaces earlier answers; allowed after the end.</summary>
    public void SetAnswers(PlaytestTime at, int? threeCards, int? checking, int? timeouts, string? note)
    {
        foreach (var answer in new[] { threeCards, checking, timeouts })
        {
            if (answer is < 1 or > 5)
            {
                throw new ArgumentOutOfRangeException(nameof(threeCards), answer, "Answers are 1–5 or skipped.");
            }
        }

        Log.Records.RemoveAll(r => r is EndAnswersRecord);
        Log.Records.Add(new EndAnswersRecord
        {
            Tick = at.Tick, Wall = W(at), Unpaused = U(at), ThreeCards = threeCards, Checking = checking, Timeouts = timeouts,
            Note = (note ?? string.Empty).Trim(),
        });
    }

    private void Add(PlaytestRecord record)
    {
        if (!Ended)
        {
            Log.Records.Add(record);
        }
    }

    private static double W(PlaytestTime at) => Math.Round(at.Wall, 3);

    private static double U(PlaytestTime at) => Math.Round(at.Unpaused, 3);
}
