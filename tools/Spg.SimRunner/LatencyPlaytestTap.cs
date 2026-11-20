using Spg.Core;
using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Playtest;
using Spg.Playtest.Records;

namespace Spg.SimRunner;

/// <summary>
/// Writes what the pressure report's latency player does as a playtest log (<c>--playtest-log</c>), the same records
/// the game writes for a human: so <see cref="PlaytestAnalyzer"/> can be checked end to end against the model it is
/// compared with. Only observes – it subscribes to events and is told when the player reads and decides.
/// <para>
/// Clock: a host's events in tick t happen when that tick has been run, at (t + 1) / ticks-per-second; the player acts
/// between ticks, at tick / ticks-per-second. Wall and unpaused seconds are the same (the model never pauses).
/// </para>
/// </summary>
public sealed class LatencyPlaytestTap
{
    private readonly Simulation _sim;
    private readonly PlaytestRecorder _recorder;
    private readonly double _ticksPerSecond;
    private readonly Dictionary<int, Demand> _shown = new();
    private readonly int[] _slots;
    private int _year = -1;

    public LatencyPlaytestTap(Simulation sim, PlaytestRecorder recorder, double ticksPerSecond)
    {
        _sim = sim;
        _recorder = recorder;
        _ticksPerSecond = ticksPerSecond;
        _slots = Enumerable.Repeat(-1, sim.Config.Demands.MaxOpen).ToArray();
        sim.Events.Subscribe<DemandRaised>(OnRaised);
        sim.Events.Subscribe<DemandAnswered>(e =>
        {
            _recorder.Answered(InTick(e.Tick), e.DemandId, e.OptionId, Tag(e.DemandId, e.Judgment), Cost(e.DemandId, e.OptionId));
            Free(e.DemandId);
        });
        sim.Events.Subscribe<DemandTimedOut>(e =>
        {
            _recorder.TimedOut(InTick(e.Tick), e.DemandId, e.OptionId, Tag(e.DemandId, e.Judgment));
            Free(e.DemandId);
        });
        sim.Events.Subscribe<DemandDropped>(e =>
        {
            _recorder.Dropped(InTick(e.Tick), e.DemandId, "dropped");
            Free(e.DemandId);
        });
        sim.Events.Subscribe<EchoFired>(e => _recorder.EchoFired(InTick(e.Tick), e.Kind, e.Text));
    }

    /// <summary>Between ticks: a sample of the town at the start of each in-game year.</summary>
    public void BetweenTicks()
    {
        var year = _sim.Clock.YearAt(_sim.State.Tick);
        if (year != _year)
        {
            _year = year;
            _recorder.TownSample(Now(), year, _sim.State.Chaos, _sim.State.Population);
        }
    }

    /// <summary>The player starts on a card: they look at it and, when it is about someone, check them (Find).</summary>
    public void Reading(Demand card)
    {
        _recorder.CardHovered(Now(), card.Id);
        if (card.SubjectId is not null)
        {
            _recorder.FindPressed(Now(), card.Id);
        }
    }

    /// <summary>The player decided: the answer is queued now and lands on the next tick.</summary>
    public void Decided(int demandId) => _recorder.AnswerChosen(Now(), demandId);

    /// <summary>The run is over (or the model stopped it): the end record, with the Verdict if there is one.</summary>
    public void End()
    {
        var verdict = _sim.Verdict;
        var summary = _sim.Summary;
        var reason = summary?.EndReason switch
        {
            RunEndReason.Reset => PlaytestNames.EndReset,
            RunEndReason.Extinction => PlaytestNames.EndDiedOut,
            _ => PlaytestNames.EndQuit,
        };
        _recorder.RunEnded(Now(), reason, _sim.State.TownLost, summary?.Years ?? _sim.State.Tick / (double)_sim.Clock.TicksPerYear,
            summary?.PeakPopulation ?? _sim.State.Stats.PeakPopulation, verdict?.Outcome.ToString(), verdict?.Title,
            verdict?.Criteria.Select(c => new CriterionScore(c.CriterionId, Math.Round(c.Score, 3), c.Weight)));
    }

    private void OnRaised(DemandRaised e)
    {
        if (_sim.State.Demands.Find<Demand>(e.DemandId) is not { } demand)
        {
            return;
        }

        _shown[e.DemandId] = demand;
        var slot = Array.IndexOf(_slots, -1);
        if (slot >= 0)
        {
            _slots[slot] = e.DemandId;
        }

        var home = e.SubjectId is { } subject ? _sim.Context.FindVillager(subject)?.HomeId : null;
        _recorder.CardShown(InTick(e.Tick), e.DemandId, e.Kind, (demand as Petition)?.Kind.ToString(), e.SubjectId, home, slot,
            _sim.State.Demands.Count, _ticksPerSecond / _sim.Config.Targets.TicksPerSecondAt1x);
    }

    private void Free(int demandId)
    {
        var slot = Array.IndexOf(_slots, demandId);
        if (slot >= 0)
        {
            _slots[slot] = -1;
        }
    }

    private string Tag(int demandId, DemandJudgment judgment) =>
        PlaytestNames.Tag(judgment.ToString(), _shown.GetValueOrDefault(demandId) is Petition p ? p.Deserved : null);

    private double Cost(int demandId, string optionId) => _shown.GetValueOrDefault(demandId)?.Option(optionId)?.Cost ?? 0;

    /// <summary>Between ticks: <see cref="TownState.Tick"/> ticks have been run.</summary>
    private PlaytestTime Now() => At(_sim.State.Tick, _sim.State.Tick);

    /// <summary>An event of tick <paramref name="tick"/> is seen once that tick has been run.</summary>
    private PlaytestTime InTick(long tick) => At(tick, tick + 1);

    private PlaytestTime At(long tick, long ticksRun) => new(tick, ticksRun / _ticksPerSecond, ticksRun / _ticksPerSecond);
}
