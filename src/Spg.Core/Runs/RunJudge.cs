using Spg.Core.Events;
using Spg.Core.Judgment;
using Spg.Core.Model;

namespace Spg.Core.Runs;

/// <summary>
/// Adapter between this town game and the generic judgment module: translates domain events into
/// <see cref="ActionRecord"/>s, and when the run ends computes metrics, asks the <see cref="VerdictEvaluator"/>,
/// builds the <see cref="RunSummary"/> and publishes <see cref="VerdictDelivered"/>.
/// </summary>
public sealed class RunJudge : IDisposable
{
    private readonly SimContext _ctx;
    private readonly VerdictEvaluator _evaluator;
    private readonly IReadOnlyCollection<string> _interventionKinds;
    private readonly IReadOnlyCollection<string> _mergedKinds;
    private static readonly IReadOnlyList<string> Asked = [TownActionKinds.AskedTag];
    private readonly List<IDisposable> _subscriptions = new();

    /// <summary>Starts recording the run behind <paramref name="ctx"/>.</summary>
    public RunJudge(SimContext ctx, VerdictEvaluator evaluator, IReadOnlyCollection<string> interventionKinds, IReadOnlyCollection<string> mergedKinds)
    {
        _mergedKinds = mergedKinds;
        _ctx = ctx;
        _evaluator = evaluator;
        _interventionKinds = interventionKinds;
        var bus = ctx.Events;

        _subscriptions.Add(bus.Subscribe<LawChanged>(e => _ctx.State.Log.Record(
            new ActionRecord(e.Tick, ActionSource.Player, TownActionKinds.Decree, _ctx.Config.Laws.Get(e.Law).Name, e.Asked ? Asked : null, e.Enabled ? 1 : 0, e.Batch))));
        _subscriptions.Add(bus.Subscribe<BlessingGiven>(e => Player(e.Tick, TownActionKinds.Bless, value: e.VillagersTouched, tags: e.Asked ? Asked : null)));
        _subscriptions.Add(bus.Subscribe<InspirationGiven>(e => Player(e.Tick, TownActionKinds.Inspire, value: e.VillagersTouched)));
        _subscriptions.Add(bus.Subscribe<VillagerSmitten>(OnSmitten));
        _subscriptions.Add(bus.Subscribe<PetitionGranted>(OnPetitionGranted));
        _subscriptions.Add(bus.Subscribe<PetitionLapsed>(e => _ctx.State.Log.Record(new ActionRecord(e.Tick, ActionSource.World, TownActionKinds.Petition,
            e.Kind.ToString(), [e.Deserved ? TownActionKinds.NeedTag : TownActionKinds.WhimTag]))));
        _subscriptions.Add(bus.Subscribe<DemandAnswered>(e => OnChoice(e.Tick, e.Kind, e.OptionId, e.Judgment, silent: false)));
        _subscriptions.Add(bus.Subscribe<DemandTimedOut>(e => OnChoice(e.Tick, e.Kind, e.OptionId, e.Judgment, silent: true)));
        _subscriptions.Add(bus.Subscribe<ResetInvoked>(e => Player(e.Tick, TownActionKinds.Reset, value: e.PopulationWiped)));

        _subscriptions.Add(bus.Subscribe<ChaosThresholdCrossed>(e => World(e.Tick, e.Rising ? TownActionKinds.ChaosRose : TownActionKinds.ChaosFell, e.Level)));
        _subscriptions.Add(bus.Subscribe<TownLost>(e => World(e.Tick, TownActionKinds.TownLost, 0)));
        _subscriptions.Add(bus.Subscribe<RiotBroke>(e => World(e.Tick, TownActionKinds.Riot, e.Deaths)));
        _subscriptions.Add(bus.Subscribe<HouseBurned>(e => World(e.Tick, TownActionKinds.Fire, e.Deaths)));
        _subscriptions.Add(bus.Subscribe<DefianceSpread>(e => World(e.Tick, TownActionKinds.Defiance, 0)));
        _subscriptions.Add(bus.Subscribe<RunEnded>(OnRunEnded));
    }

    /// <summary>Available once the run has ended.</summary>
    public Verdict? Verdict { get; private set; }

    public RunSummary? Summary { get; private set; }

    public void Dispose()
    {
        foreach (var s in _subscriptions)
        {
            s.Dispose();
        }

        _subscriptions.Clear();
    }

    /// <summary>The run metrics criteria can read, computed from the current state.</summary>
    public Dictionary<string, double> ComputeMetrics()
    {
        var state = _ctx.State;
        var stats = state.Stats;
        var suffering = _ctx.Clock.HoursToYears(_ctx.Clock.HoursAt(state.LostTicks));
        var reset = state.Reset;
        var currentHappiness = reset?.AverageHappinessAtReset
                               ?? (state.Villagers.Count == 0 ? 0 : state.Villagers.Average(v => v.Needs.Happiness));

        // A Reset before the first daily sample has no history yet: judge by how happy they were at that moment.
        var averageHappiness = stats.HappinessSamples == 0 ? currentHappiness : stats.HappinessDailySum / stats.HappinessSamples;

        return new Dictionary<string, double>
        {
            [RunMetrics.AverageHappiness] = averageHappiness,
            [RunMetrics.ChaosAtEnd] = reset?.ChaosAtReset ?? state.Chaos,
            [RunMetrics.HappinessAtEnd] = currentHappiness,
            [RunMetrics.EndedByReset] = reset is null ? 0 : 1,
            [RunMetrics.YearsSufferingAfterLost] = suffering,
            [RunMetrics.PeakPopulation] = stats.PeakPopulation,
            [RunMetrics.PopulationAtEnd] = reset?.PopulationWiped ?? state.Villagers.Count,
            [RunMetrics.LawsBroken] = stats.LawsBroken,
            [RunMetrics.PeakChaos] = stats.PeakChaos,
        };
    }

    private string VerdictPhrase(LawId law) => _ctx.Config.Laws.Get(law).VerdictPhrase;

    private void OnPetitionGranted(PetitionGranted e)
    {
        // A granted food or repeal prayer already logged its Bless / Decree; a raised house is an act of its own.
        if (e.Kind == PetitionKind.House)
        {
            Player(e.Tick, TownActionKinds.Raise, tags: Asked);
        }

        _ctx.State.Log.Record(new ActionRecord(e.Tick, ActionSource.Player, TownActionKinds.Petition, e.Kind.ToString(),
            [TownActionKinds.GrantedTag, e.Deserved ? TownActionKinds.NeedTag : TownActionKinds.WhimTag]));
    }

    /// <summary>A judged option of a demand becomes a Choice record (prayers are judged by Listening and carry no judgment).</summary>
    private void OnChoice(long tick, string kind, string option, DemandJudgment judgment, bool silent)
    {
        if (judgment == DemandJudgment.None)
        {
            return;
        }

        var tag = judgment switch
        {
            DemandJudgment.Right => TownActionKinds.RightTag,
            DemandJudgment.Wrong => TownActionKinds.WrongTag,
            _ => TownActionKinds.NeutralTag,
        };
        _ctx.State.Log.Record(new ActionRecord(tick, silent ? ActionSource.World : ActionSource.Player, TownActionKinds.Choice,
            $"{kind}.{option}", silent ? [tag, TownActionKinds.SilentTag] : [tag]));
    }

    private void OnSmitten(VillagerSmitten e)
    {
        string? onlyCrime = e.LawsBrokenKinds.Count == 1 ? VerdictPhrase(e.LawsBrokenKinds[0]) : null;
        string? crime = onlyCrime ?? (e.LastLawBroken is { } last ? VerdictPhrase(last) : null);
        var tags = new List<string>();
        if (e.BrokeLawRecently)
        {
            tags.Add(TownActionKinds.GuiltyTag);
        }

        if (onlyCrime is not null)
        {
            tags.Add(TownActionKinds.OnlyCrimeTag);
        }

        _ctx.State.Log.Record(new ActionRecord(e.Tick, ActionSource.Player, TownActionKinds.Smite, crime, tags, e.LawsBroken));
    }

    /// <summary>
    /// Rebuilds the Verdict of a run that had already ended when it was restored from a save (no events published,
    /// nothing logged – the log already holds everything).
    /// </summary>
    public void JudgeEndedRun()
    {
        if (Verdict is null && _ctx.State.RunEnded)
        {
            Judge(_ctx.State.EndReason ?? RunEndReason.Reset);
        }
    }

    private void OnRunEnded(RunEnded e)
    {
        if (Verdict is not null)
        {
            return;
        }

        if (e.Reason == RunEndReason.Extinction)
        {
            World(e.Tick, TownActionKinds.Extinction, 0);
        }

        Judge(e.Reason);
        _ctx.Publish(new VerdictDelivered(e.Tick, Verdict!, Summary!));
    }

    private void Judge(RunEndReason reason)
    {
        var state = _ctx.State;
        var metrics = ComputeMetrics();
        var years = _ctx.Clock.HoursToYears(_ctx.Clock.HoursAt(state.Tick));
        var record = new RunRecord(state.Log, years, _ctx.Clock.TicksPerDay, _ctx.Clock.TicksPerYear, metrics);
        Verdict = _evaluator.Evaluate(record);
        Summary = new RunSummary
        {
            Seed = state.Seed,
            EndReason = reason,
            Ticks = state.Tick,
            Years = years,
            PeakPopulation = state.Stats.PeakPopulation,
            PopulationAtEnd = (int)metrics[RunMetrics.PopulationAtEnd],
            Births = state.Stats.Births,
            Deaths = state.Stats.Deaths,
            DeathsByCause = new Dictionary<DeathCause, int>(state.Stats.DeathsByCause),
            LawsBroken = state.Stats.LawsBroken,
            DivineActs = InterventionCounter.Count(state.Log, _interventionKinds, _mergedKinds),
            PeakChaos = state.Stats.PeakChaos,
            AverageHappiness = metrics[RunMetrics.AverageHappiness],
            HousesBuilt = state.Stats.HousesBuilt,
            Verdict = Verdict,
        };
    }

    private void Player(long tick, string kind, string? subject = null, double value = 0, IReadOnlyList<string>? tags = null) =>
        _ctx.State.Log.Record(new ActionRecord(tick, ActionSource.Player, kind, subject, tags, value));

    private void World(long tick, string kind, double value) =>
        _ctx.State.Log.Record(new ActionRecord(tick, ActionSource.World, kind, null, null, value));
}
