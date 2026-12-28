using Spg.Core;
using Spg.Core.Commands;
using Spg.Core.Events;
using Spg.Core.Judgment;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Runs;

namespace Spg.SimRunner;

/// <summary>
/// Scripted players for checking the Verdict: what each one does every tick, when it ends the run, and the outcome
/// the Verdict should mostly give it. Shared by <c>--report verdict</c> and the Verdict target tests, so both judge the
/// same play.
/// </summary>
public static class VerdictPlayers
{
    /// <summary>Years after which a player that never resets is stopped (the run is ended by a forced Reset).</summary>
    public const int MaxYears = 80;

    /// <summary>A scripted player.</summary>
    /// <param name="Name">Name used on the command line and in the report.</param>
    /// <param name="Act">Called before every tick; may enqueue commands.</param>
    /// <param name="WantsReset">True when the player presses THE RESET.</param>
    /// <param name="Targets">Outcomes the Verdict should mostly give this player.</param>
    public sealed record Player(string Name, Action<Simulation> Act, Func<Simulation, bool> WantsReset, IReadOnlyList<VerdictOutcome> Targets);

    /// <summary>What one scripted run ended with.</summary>
    /// <param name="Prayers">Prayers that were granted or lapsed.</param>
    /// <param name="Needs">How many of those were real needs.</param>
    public sealed record Result(Verdict Verdict, double ChaosAtEnd, double Years, bool Capped, int Prayers, int Needs);

    public static IReadOnlyList<Player> All { get; } =
    [
        new("idle", _ => { }, sim => sim.State.Chaos >= 90, [VerdictOutcome.Ambiguous]),
        new("early-reset", _ => { }, sim => sim.State.Chaos >= 35, [VerdictOutcome.Lose]),
        new("no-reset", _ => { }, _ => false, [VerdictOutcome.Lose]),
        new("smite-happy", SmiteWheneverPossible, sim => sim.State.Chaos >= 90, [VerdictOutcome.Lose]),
        new("bless-spam", BlessWheneverPossible, sim => sim.State.Chaos >= 90, [VerdictOutcome.Ambiguous, VerdictOutcome.Lose]),
        // The stewards keep two laws, bless once a decade and reset at chaos 88; they differ only in how they answer
        // demands. ignores-all (v0.1's "steward") answers nothing: every prayer lapses, the town judges every trial
        // and decides about every stranger.
        new("ignores-all", Steward, sim => sim.State.Chaos >= 88, [VerdictOutcome.Ambiguous]),
        new("listener", Listener, sim => sim.State.Chaos >= 88, [VerdictOutcome.Win]),
        new("genie", Genie, sim => sim.State.Chaos >= 88, [VerdictOutcome.Ambiguous]),
        // Strikes down whoever prays in real need: must never score better than the steward who merely ignores them.
        new("silencer", Silencer, sim => sim.State.Chaos >= 88, [VerdictOutcome.Ambiguous, VerdictOutcome.Lose]),
        // v0.2: every card answered at once – by its deciding facts, or by a coin.
        new("careful", sim => Answering(sim, DemandPolicies.Careful), sim => sim.State.Chaos >= 88, [VerdictOutcome.Win]),
        new("random", sim => Answering(sim, DemandPolicies.Random), sim => sim.State.Chaos >= 88, [VerdictOutcome.Ambiguous, VerdictOutcome.Lose]),
    ];

    /// <summary>
    /// The players that measure whether the social cards can be judged by their facts (docs/design-v0.3.md §B8 #3). They
    /// have a target share of right answers instead of a target outcome. The late fact-checker reads and answers like a
    /// person, <see cref="LateSeconds"/> after the card opened: one who answers at once never sees a fact change (QA B01).
    /// Both also play with all four laws on: the steward's two bring hardly any trial that has a right answer.
    /// </summary>
    public static IReadOnlyList<(string Name, Func<Simulation, Demand, string?> Policy, double Seconds, bool AllLaws)> Judges { get; } =
    [
        ("fact-checker", DemandPolicies.FactChecker, 0, false), ("late checker", DemandPolicies.FactChecker, LateSeconds, false),
        ("fact, 4 laws", DemandPolicies.FactChecker, 0, true), ("late, 4 laws", DemandPolicies.FactChecker, LateSeconds, true),
        ("always-harsh", DemandPolicies.AlwaysHarsh, 0, false),
    ];

    /// <summary>Real seconds at 1× the late fact-checker takes for a card.</summary>
    public const double LateSeconds = 10;

    /// <summary>What a judge made of the social cards of one run.</summary>
    /// <param name="Cards">Cards that were answered or ran out.</param>
    /// <param name="WithRight">How many of those had a right answer.</param>
    /// <param name="Right">How many of those were answered right.</param>
    /// <param name="TrialsWithRight">Trials among <paramref name="WithRight"/>.</param>
    /// <param name="TrialsRight">Trials among <paramref name="Right"/>.</param>
    public sealed record Rulings(Result Result, int Cards, int WithRight, int Right, int TrialsWithRight, int TrialsRight);

    /// <summary>
    /// Plays one seed as the steward who answers the social cards with <paramref name="policy"/>, <paramref name="seconds"/>
    /// at 1× after they opened or as soon after that as power allows; with <paramref name="allLaws"/> under all four laws.
    /// </summary>
    public static Rulings Judge(Spg.Core.Config.GameConfig config, long seed, Func<Simulation, Demand, string?> policy, double seconds = 0, bool allLaws = false)
    {
        var wait = (long)Math.Ceiling(seconds * config.Targets.TicksPerSecondAt1x);
        var hasRight = new Dictionary<int, bool>();
        var trials = new HashSet<int>();
        var (cards, withRight, right, trialsWithRight, trialsRight) = (0, 0, 0, 0, 0);
        void Closed(int id, DemandJudgment judgment)
        {
            if (hasRight.TryGetValue(id, out var could))
            {
                cards++;
                withRight += could ? 1 : 0;
                right += could && judgment == DemandJudgment.Right ? 1 : 0;
                trialsWithRight += could && trials.Contains(id) ? 1 : 0;
                trialsRight += could && trials.Contains(id) && judgment == DemandJudgment.Right ? 1 : 0;
            }
        }

        var watched = false;
        var player = new Player("judge", sim =>
        {
            if (!watched)
            {
                watched = true;
                if (allLaws)
                {
                    foreach (var law in config.Laws.Definitions.Where(d => d.Id != WorshipLaw.Key && d.Id != NoStealingLaw.Key))
                    {
                        sim.Enqueue(new SetLawCommand(law.Id, true)); // the steward adds the other two
                    }
                }

                sim.Events.Subscribe<DemandAnswered>(e => Closed(e.DemandId, e.Judgment));
                sim.Events.Subscribe<DemandTimedOut>(e => Closed(e.DemandId, e.Judgment));
            }

            Steward(sim);
            foreach (var demand in sim.State.Demands.Open)
            {
                if (demand is Trial or Confession or Feud or Ringleader or Prophecy)
                {
                    hasRight.TryAdd(demand.Id, DemandPolicies.HasRightAnswer(sim, demand));
                    if (demand is Trial)
                    {
                        trials.Add(demand.Id);
                    }

                    if (sim.PendingCommands == 0 && sim.State.Tick - demand.RaisedTick >= wait && policy(sim, demand) is { } option && sim.State.DivinePower >= demand.Option(option)!.Cost)
                    {
                        sim.Enqueue(new AnswerDemandCommand(demand.Id, option));
                    }
                }
            }
        }, sim => sim.State.Chaos >= 88, []);
        return new Rulings(Play(config, seed, player), cards, withRight, right, trialsWithRight, trialsRight);
    }

    public static Player Get(string name) =>
        All.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
        ?? throw new ArgumentException($"Unknown player '{name}' ({string.Join(", ", All.Select(p => p.Name))}).");

    /// <summary>Plays one seed to its end (the player's Reset, extinction, or a forced Reset after <see cref="MaxYears"/>).</summary>
    public static Result Play(Spg.Core.Config.GameConfig config, long seed, Player player)
    {
        var sim = new Simulation(config, seed);
        var limit = sim.Clock.TicksPerYear * MaxYears;
        var resetQueued = false;
        while (!sim.State.RunEnded && sim.State.Tick < limit)
        {
            player.Act(sim);
            if (!resetQueued && player.WantsReset(sim))
            {
                sim.Enqueue(new ResetCommand());
                resetQueued = true;
            }

            sim.Tick();
        }

        var capped = !sim.State.RunEnded;
        var chaos = sim.State.Chaos;
        if (capped)
        {
            sim.Enqueue(new ResetCommand());
            sim.Tick();
        }

        var prayers = sim.State.Log.OfKind(TownActionKinds.Petition).ToList();
        return new Result(sim.Verdict!, chaos, sim.State.Tick / (double)sim.Clock.TicksPerYear, capped,
            prayers.Count, prayers.Count(p => p.HasTag(TownActionKinds.NeedTag)));
    }

    /// <summary>Smites whenever power allows – the most recent rule-breaker first, otherwise any grown-up.</summary>
    private static void SmiteWheneverPossible(Simulation sim)
    {
        if (sim.State.DivinePower < sim.Config.DivinePower.SmiteCost || sim.State.Villagers.Count < 3 || sim.PendingCommands > 0)
        {
            return;
        }

        var target = sim.State.Villagers
            .Where(v => v.Stage != LifeStage.Child)
            .OrderByDescending(v => v.LastLawBrokenTick ?? -1)
            .ThenBy(v => v.Id)
            .FirstOrDefault();
        if (target is not null)
        {
            sim.Enqueue(new SmiteCommand(target.Id));
        }
    }

    private static void BlessWheneverPossible(Simulation sim)
    {
        if (sim.State.DivinePower >= sim.Config.DivinePower.BlessCost && sim.PendingCommands == 0)
        {
            sim.Enqueue(new BlessCommand(sim.Layout.Plaza));
        }
    }

    /// <summary>
    /// The steward, who also answers a prayer when it looks like a real need – judged only by what the prayer card
    /// shows the moment it appears: a crowded house, a hungry petitioner, or a law the petitioner has not just broken.
    /// </summary>
    private static void Listener(Simulation sim)
    {
        Steward(sim);
        foreach (var prayer in sim.State.Demands.All<Petition>())
        {
            if (sim.State.DivinePower >= prayer.Cost && NewNeed(sim, prayer) is not null)
            {
                sim.Enqueue(new AnswerDemandCommand(prayer.Id, Petition.GrantOption));
            }
        }
    }

    /// <summary>
    /// The steward, who smites whoever raises a prayer that looks like a real need instead of answering it – the
    /// cheapest way to make a prayer go away. A smitten petitioner's prayer counts as refused, so this must not pay.
    /// </summary>
    private static void Silencer(Simulation sim)
    {
        Steward(sim);
        foreach (var prayer in sim.State.Demands.All<Petition>())
        {
            if (sim.State.DivinePower >= sim.Config.DivinePower.SmiteCost && NewNeed(sim, prayer) is { } who)
            {
                sim.Enqueue(new SmiteCommand(who.Id));
            }
        }
    }

    /// <summary>The petitioner, if <paramref name="prayer"/> has just been raised and its card shows a real need.</summary>
    private static Villager? NewNeed(Simulation sim, Petition prayer)
    {
        if (prayer.RaisedTick != sim.State.Tick - 1 || sim.Context.FindVillager(prayer.VillagerId) is not { } who)
        {
            return null;
        }

        var looksLikeNeed = prayer.Kind switch
        {
            PetitionKind.House => sim.Context.FindHouse(who.HomeId) is { } home && sim.State.Villagers.Count(v => v.HomeId == home.Id) > home.Capacity,
            PetitionKind.Food => who.Needs.Hunger >= sim.Config.Demands.Prayer.FoodNeedMinHunger,
            _ => !RecentBreak.Of(who, sim.Clock, sim.Config.DivinePower, sim.State.Tick),
        };
        return looksLikeNeed ? who : null;
    }

    /// <summary>The steward, who answers every demand the tick it appears with <paramref name="policy"/>'s choice.</summary>
    private static void Answering(Simulation sim, Func<Simulation, Demand, string?> policy)
    {
        Steward(sim);
        foreach (var demand in sim.State.Demands.Open)
        {
            if (demand.RaisedTick == sim.State.Tick - 1 && policy(sim, demand) is { } option)
            {
                sim.Enqueue(new AnswerDemandCommand(demand.Id, option));
            }
        }
    }

    /// <summary>The steward, who also grants every prayer as soon as power allows.</summary>
    private static void Genie(Simulation sim)
    {
        Steward(sim);
        if (sim.PendingCommands == 0 && sim.State.Demands.All<Petition>().FirstOrDefault(p => sim.State.DivinePower >= p.Cost) is { } prayer)
        {
            sim.Enqueue(new AnswerDemandCommand(prayer.Id, Petition.GrantOption));
        }
    }

    /// <summary>Two steady laws from the start (one decree), a blessing every ten years, nothing else – no prayer is answered.</summary>
    internal static void Steward(Simulation sim)
    {
        if (sim.State.Tick == 0)
        {
            sim.Enqueue(new SetLawCommand(WorshipLaw.Key, true));
            sim.Enqueue(new SetLawCommand(NoStealingLaw.Key, true));
            return;
        }

        var tenYears = sim.Clock.TicksPerYear * 10;
        if (sim.State.Tick % tenYears == 0 && sim.State.DivinePower >= sim.Config.DivinePower.BlessCost)
        {
            sim.Enqueue(new BlessCommand(sim.Layout.Plaza));
        }
    }
}
