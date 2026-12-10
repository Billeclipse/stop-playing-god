using Spg.Core.Commands;
using Spg.Core.Config;
using Spg.Core.Model;

namespace StopPlayingGod.Tests;

/// <summary>
/// Works out a <see cref="TrailerPlan"/> for one seed (D96) by running Core headless ahead of the recording: where the
/// nine beats can happen, and the few commands that make them happen (a decree, three card answers, three powers, THE
/// RESET). A choice that needs a look into the future (which law gets broken first, whether the cards can still be
/// answered) is tried on a replayed copy (<see cref="TrailerProbe.Replay"/>) and kept only if it works. It only picks
/// moments and queues commands a player could give – no rule is decided here. Throws when the seed misses a beat.
/// </summary>
public sealed class TrailerPlanner
{
    /// <summary>The growth time-lapse samples the town at this hour of the year: 14:00 on day two, autumn, ripe fields.</summary>
    public const int GrowthHourOfYear = 38;

    /// <summary>Beat 4: hours after the cards are all open at which the prayer, the trial and the strangers are answered.</summary>
    public static readonly int[] AnswerAfter = [5, 8, 11];

    /// <summary>Beat 5: hours after the blessing that the inspiration and the smite land.</summary>
    public const int InspireAfter = 5;

    public const int SmiteAfter = 10;

    /// <summary>Beat 6: the crowd is shown from this hour of the morning after a midnight riot.</summary>
    public const int CrowdHour = 9;

    private static readonly LawId[] VisibleLaws = [Spg.Core.Laws.NoStealingLaw.Key, Spg.Core.Laws.WorshipLaw.Key, Spg.Core.Laws.RestDayLaw.Key];

    private readonly GameConfig _config;
    private readonly long _seed;
    private readonly int _growthYears;
    private TrailerProbe _probe;

    public TrailerPlanner(GameConfig config, long seed, int growthYears)
    {
        _config = config;
        _seed = seed;
        _growthYears = growthYears;
        _probe = new TrailerProbe(config, seed);
    }

    public TrailerPlan Plan()
    {
        try
        {
            var plan = new TrailerPlan { Seed = _seed, FirstMorning = 7 };
            var year = _probe.Sim.Clock.TicksPerYear;
            plan.SeasonsFrom = year + 6;
            plan.SeasonsTo = plan.SeasonsFrom + year;
            plan.GrowthTo = (_growthYears * year) + GrowthHourOfYear;
            _probe.StepTo(plan.GrowthTo);
            PlanLaw(plan);
            PlanCards(plan);
            PlanPowers(plan);
            PlanCrowd(plan);
            PlanFire(plan);
            PlanRiotAndLost(plan);
            plan.ResetTick = Math.Max(plan.RiotTick + 16, plan.LostTick + 12);
            _probe.StepTo(plan.ResetTick);
            _probe.Cue(new ResetCommand(), "THE RESET");
            _probe.StepTo(plan.ResetTick + 1);
            Require(_probe.Sim.State.RunEnded, "THE RESET did not end the run");
            plan.Cues = _probe.Cues.ToList();
            return plan;
        }
        finally
        {
            _probe.Dispose();
        }
    }

    /// <summary>Beat 3: the law whose first breach by day, by someone out of doors, comes soonest after the decree.</summary>
    private void PlanLaw(TrailerPlan plan)
    {
        var decree = plan.GrowthTo + 1;
        (LawId Law, long Tick, int Villager)? best = null;
        foreach (var law in VisibleLaws)
        {
            using var branch = TrailerProbe.Replay(_config, _seed, _probe.Cues, decree);
            branch.Cue(new SetLawCommand(law, true), $"decree {law}");
            while (branch.Tick < decree + 48 && (best is null || branch.Tick < best.Value.Tick))
            {
                branch.Step();
                var breach = branch.Breaks.FirstOrDefault(b => b.Law == law && Outdoors(branch, b.Villager));
                if (breach != default && branch.HourOfDay is >= 9 and <= 16)
                {
                    best = (law, branch.Tick, breach.Villager);
                    break;
                }
            }
        }

        Require(best is not null, "no law is broken by day out of doors within two days of a decree");
        plan.Law = best!.Value.Law;
        plan.DecreeTick = decree;
        plan.BreakTick = best.Value.Tick;
        plan.Breaker = best.Value.Villager;
        _probe.StepTo(decree);
        _probe.Cue(new SetLawCommand(plan.Law, true), $"decree {plan.Law}");
        _probe.StepTo(plan.BreakTick);
        Require(_probe.Breaks.Any(b => b.Villager == plan.Breaker), "the replayed breach did not happen");
    }

    /// <summary>
    /// Beat 4: mornings with cards open and Divine Power for a prayer, until a prayer has been granted, a trial pardoned
    /// and strangers welcomed – in one shot when they are open together, else one shot per morning that has some of them.
    /// </summary>
    private void PlanCards(TrailerPlan plan)
    {
        var limit = _probe.Sim.Clock.TicksPerYear * 56;
        var needed = new List<string> { Petition.KindName, Trial.KindName, Strangers.KindName };
        var shots = new List<TrailerCardShot>();
        _probe.StepTo(plan.BreakTick + 12);
        while (needed.Count > 0 && _probe.Tick < limit && !_probe.Sim.State.IsLost)
        {
            _probe.Step();
            if (_probe.HourOfDay is < 8 or > 12 || Cards(_probe, needed) is not { Count: > 0 } cards)
            {
                continue;
            }

            var start = _probe.Tick;
            var branch = TrailerProbe.Replay(_config, _seed, _probe.Cues, start);
            if (Answer(branch, start, cards))
            {
                _probe.Dispose();
                _probe = branch;
                var subject = cards.Select(c => c.SubjectId).FirstOrDefault(id => id is not null);
                shots.Add(new TrailerCardShot(start, subject, cards.Select((_, i) => start + AnswerAfter[i]).ToArray()));
                needed.RemoveAll(kind => cards.Any(c => c.KindId == kind));
                _probe.StepTo(start + AnswerAfter[cards.Count - 1] + 12);
                continue;
            }

            branch.Dispose();
        }

        Require(needed.Count == 0, $"no card to answer for {string.Join(", ", needed)} before year 56");
        plan.CardShots = shots;
    }

    /// <summary>Beat 5: a morning with power for all three; targets out of doors near the plaza, so one shot holds them.</summary>
    private void PlanPowers(TrailerPlan plan)
    {
        var costs = _config.DivinePower.BlessCost + _config.DivinePower.InspireCost + _config.DivinePower.SmiteCost + 5;
        _probe.StepTo(plan.CardShots[^1].Answers[^1] + 12);
        while (!_probe.Sim.State.IsLost)
        {
            _probe.Step();
            if (_probe.HourOfDay is not (9 or 10) || _probe.Sim.State.DivinePower < costs)
            {
                continue;
            }

            var start = _probe.Tick;
            var branch = TrailerProbe.Replay(_config, _seed, _probe.Cues, start);
            if (UsePowers(branch, start, plan))
            {
                _probe.Dispose();
                _probe = branch;
                plan.BlessTick = start;
                return;
            }

            branch.Dispose();
        }

        throw new InvalidOperationException("never enough Divine Power by day for bless, inspire and smite");
    }

    /// <summary>
    /// Beat 6: the first riot whose next morning has a house at twice its capacity (red counts, the plaza's "+N"). Hunger
    /// is not asked for: people eat in the morning, so whether hungry balloons show is up to the town.
    /// </summary>
    private void PlanCrowd(TrailerPlan plan)
    {
        _probe.StepTo(plan.SmiteTick + 12);
        while (!_probe.Sim.State.IsLost)
        {
            _probe.Step();
            if (!_probe.Riot)
            {
                continue;
            }

            var morning = _probe.NextHour(CrowdHour);
            _probe.StepTo(morning);
            var state = _probe.Sim.State;
            var overfull = state.Houses.Any(h => state.Villagers.Count(v => v.HomeId == h.Id) >= h.Capacity * 2);
            if (!state.IsLost && overfull)
            {
                plan.CrowdTick = morning;
                return;
            }
        }

        throw new InvalidOperationException("no riot morning with a house at twice its capacity before the town is lost");
    }

    /// <summary>Beat 7: the first house fire after the crowd beat, while the town still has its colours.</summary>
    private void PlanFire(TrailerPlan plan)
    {
        _probe.StepTo(plan.CrowdTick + 12);
        while (!_probe.Sim.State.IsLost)
        {
            _probe.Step();
            if (_probe.Fire is { } plot && !_probe.Sim.State.IsLost)
            {
                plan.FireTick = _probe.Tick;
                plan.FireTile = plot;
                return;
            }
        }

        throw new InvalidOperationException("no house fire between the crowd beat and the fall");
    }

    /// <summary>Beat 8: the last riot before the town is lost (or, failing that, the first one after it) and the fall.</summary>
    private void PlanRiotAndLost(TrailerPlan plan)
    {
        _probe.StepTo(plan.FireTick + 10);
        long? riot = null;
        while (!_probe.Sim.State.IsLost && !_probe.Sim.State.RunEnded)
        {
            _probe.Step();
            if (_probe.Riot)
            {
                riot = _probe.Tick;
            }

            if (_probe.Lost)
            {
                plan.LostTick = _probe.Tick;
            }
        }

        Require(plan.LostTick > 0, "the town is never lost");
        var limit = plan.LostTick + (_probe.Sim.Clock.TicksPerDay * 6);
        while (riot is null && _probe.Tick < limit && !_probe.Sim.State.RunEnded)
        {
            _probe.Step();
            if (_probe.Riot)
            {
                riot = _probe.Tick;
            }
        }

        Require(riot is not null, "no riot near the fall");
        plan.RiotTick = riot!.Value;
    }

    /// <summary>
    /// The open cards of the <paramref name="kinds"/> still needed, one per kind in prayer–trial–strangers order, each
    /// with a day left (a prayer only if Divine Power pays for it).
    /// </summary>
    private static List<Demand> Cards(TrailerProbe probe, List<string> kinds)
    {
        var open = probe.Sim.State.Demands.Open;
        var tick = probe.Tick;
        var cards = new List<Demand>();
        foreach (var kind in kinds)
        {
            var card = open.FirstOrDefault(d => d.KindId == kind && d.ExpiresTick - tick > 24);
            if (card is null || (kind == Petition.KindName && (card.Option(Petition.GrantOption)?.Cost ?? double.MaxValue) + 5 > probe.Sim.State.DivinePower))
            {
                continue;
            }

            cards.Add(card);
        }

        return cards;
    }

    /// <summary>Grants a prayer, pardons the accused, welcomes strangers – one card per <see cref="AnswerAfter"/> step; false if one can't be.</summary>
    private static bool Answer(TrailerProbe probe, long start, List<Demand> cards)
    {
        for (var i = 0; i < cards.Count; i++)
        {
            probe.StepTo(start + AnswerAfter[i]);
            var demand = cards[i];
            var option = demand.KindId == Petition.KindName ? Petition.GrantOption : demand.KindId == Trial.KindName ? Trial.PardonOption : Strangers.WelcomeOption;
            var open = probe.Sim.State.Demands.Open.FirstOrDefault(d => d.Id == demand.Id);
            if (open?.Option(option) is not { Choosable: true } choice || choice.Cost > probe.Sim.State.DivinePower)
            {
                return false;
            }

            probe.Cue(new AnswerDemandCommand(demand.Id, option), $"answer {demand.KindId} {demand.Id}: {option}");
            probe.Step();
            if (probe.Sim.State.Demands.Open.Any(d => d.Id == demand.Id))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Bless the plaza now, inspire an adult a few tiles off it, then smite another near it.</summary>
    private bool UsePowers(TrailerProbe probe, long start, TrailerPlan plan)
    {
        var plaza = probe.Sim.Layout.Plaza;
        probe.Cue(new BlessCommand(plaza), "bless the plaza");
        probe.StepTo(start + InspireAfter);
        if (NearPlaza(probe, null) is not { } inspired)
        {
            return false;
        }

        var tile = probe.Sim.Context.FindVillager(inspired)!.Tile;
        probe.Cue(new InspireCommand(tile), $"inspire at {tile}");
        probe.StepTo(start + SmiteAfter);
        if (NearPlaza(probe, inspired) is not { } target)
        {
            return false;
        }

        probe.Cue(new SmiteCommand(target), $"smite villager {target}");
        probe.Step();
        if (probe.Sim.Context.FindVillager(target) is not null)
        {
            return false;
        }

        plan.InspireTick = start + InspireAfter;
        plan.InspireTile = tile;
        plan.SmiteTick = start + SmiteAfter;
        plan.SmiteTarget = target;
        return true;
    }

    /// <summary>
    /// An adult out of doors within one 3× shot of the plaza, on the emptiest tile (so the crowd cap does not hide them),
    /// then the furthest from the plaza's centre column (Core keeps most people within a tile or two of it).
    /// </summary>
    private static int? NearPlaza(TrailerProbe probe, int? not)
    {
        var plaza = probe.Sim.Layout.Plaza;
        var villagers = probe.Sim.State.Villagers;
        return villagers
            .Where(v => v.Stage == LifeStage.Adult && v.Id != not && Outdoors(probe, v.Id) && v.Activity != Activity.Worship)
            .Where(v => Math.Abs(v.Tile.X - plaza.X) <= 9 && Math.Abs(v.Tile.Y - plaza.Y) <= 4)
            .OrderBy(v => villagers.Count(o => o.Tile == v.Tile))
            .ThenByDescending(v => Math.Abs(v.Tile.X - plaza.X))
            .ThenBy(v => v.Id)
            .Select(v => (int?)v.Id)
            .FirstOrDefault();
    }

    /// <summary>Drawn on the map: everyone but those asleep or with their partner at home (VillagersLayer's indoor rule).</summary>
    private static bool Outdoors(TrailerProbe probe, int id) =>
        probe.Sim.Context.FindVillager(id) is { } v && v.Activity is not (Activity.Sleep or Activity.Reproduce);

    private static void Require(bool condition, string what)
    {
        if (!condition)
        {
            throw new InvalidOperationException(what);
        }
    }
}
