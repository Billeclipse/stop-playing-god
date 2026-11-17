using Spg.Core.Demands;
using Spg.Core.Events;
using Spg.Core.Model;

namespace Spg.Core.Systems;

/// <summary>
/// The demand queue's clock (docs/design-v0.2.md §2.1). Every tick it drops demands that can no longer be answered,
/// lets the town act by itself on those whose countdown ran out (the default option – judged like an answer), and
/// raises a new demand when one is due and fewer than <c>maxOpen</c> are open. One cadence serves every kind and speeds
/// up as the town grows (pillar 1: the god is always slightly losing); the kind is picked by weight among those someone
/// could raise. What a demand asks and what each answer does belongs to its <see cref="IDemandKind"/>. A lost town asks
/// for nothing.
/// </summary>
public sealed class DemandSystem : ISimulationSystem
{
    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        var state = ctx.State;
        var cfg = ctx.Config.Demands;
        if (state.IsLost)
        {
            CloseAll(ctx);
            return;
        }

        CloseOld(ctx);

        state.NextDemandTick ??= (long)Math.Round(cfg.FirstAfterYears * ctx.Clock.TicksPerYear);
        if (ctx.Tick < state.NextDemandTick || state.Villagers.Count < cfg.MinPopulation)
        {
            return;
        }

        if (state.Demands.Count >= cfg.MaxOpen)
        {
            // Due, but every slot is taken: the demand waits for one – not for ever.
            if (ctx.Tick - state.NextDemandTick > cfg.QueueYears * ctx.Clock.TicksPerYear)
            {
                Schedule(ctx);
            }

            return;
        }

        if (PickKind(ctx)?.Raise(ctx) is { } raised)
        {
            Open(ctx, raised);
            Schedule(ctx);
        }
        else
        {
            state.NextDemandTick = ctx.Tick + Math.Max(1, (long)Math.Round(cfg.RetryDays * ctx.Clock.TicksPerDay));
        }
    }

    /// <summary>
    /// Answers <paramref name="demand"/> with <paramref name="option"/> on the god's behalf. False if it could not be
    /// applied now (the rejection is published and the demand stays open, in its place).
    /// </summary>
    public static bool Answer(SimContext ctx, Demand demand, DemandOption option)
    {
        // Out of the queue while the answer is applied, so effects that settle demands (a Smite) never see it.
        var open = ctx.State.Demands.Open;
        var index = open.IndexOf(demand);
        open.RemoveAt(index);
        if (DemandKinds.Of(demand).Apply(ctx, demand, option, silent: false) is not { } resolution)
        {
            open.Insert(index, demand);
            return false;
        }

        ctx.Publish(new DemandAnswered(ctx.Tick, demand.Id, demand.KindId, resolution.OptionId, resolution.Judgment, resolution.Outcome));
        return true;
    }

    /// <summary>
    /// The god can no longer answer anything – THE RESET falls or the town is lost. Every open demand leaves the queue;
    /// each kind settles what it owes the record (a real need left open counts as refused). Nothing is judged silent.
    /// </summary>
    public static void CloseAll(SimContext ctx)
    {
        var queue = ctx.State.Demands;
        if (queue.Count == 0)
        {
            return;
        }

        var closing = queue.Open.ToList();
        queue.Open.Clear();
        foreach (var demand in closing)
        {
            DemandKinds.Of(demand).CloseUnanswered(ctx, demand);
            ctx.Publish(new DemandDropped(ctx.Tick, demand.Id, demand.KindId));
        }
    }

    /// <summary>A plain Smite struck down <paramref name="target"/>: every open demand about them is settled now.</summary>
    public static void OnSmitten(SimContext ctx, Villager target)
    {
        var open = ctx.State.Demands.Open;
        for (var i = open.Count - 1; i >= 0; i--)
        {
            var demand = open[i];
            if (demand.SubjectId != target.Id)
            {
                continue;
            }

            open.RemoveAt(i);
            if (DemandKinds.Of(demand).OnSubjectSmitten(ctx, demand, target) is { } resolution)
            {
                ctx.Publish(new DemandAnswered(ctx.Tick, demand.Id, demand.KindId, resolution.OptionId, resolution.Judgment, resolution.Outcome));
            }
            else
            {
                ctx.Publish(new DemandDropped(ctx.Tick, demand.Id, demand.KindId));
            }
        }
    }

    /// <summary>One of the kinds someone could raise now, by weight; null if none can.</summary>
    private static IDemandKind? PickKind(SimContext ctx)
    {
        var total = 0.0;
        var eligible = new List<(IDemandKind Kind, double Weight)>();
        foreach (var kind in DemandKinds.All)
        {
            var weight = kind.Weight(ctx);
            if (weight > 0 && kind.CanRaise(ctx))
            {
                eligible.Add((kind, weight));
                total += weight;
            }
        }

        if (eligible.Count <= 1)
        {
            return eligible.Count == 0 ? null : eligible[0].Kind;
        }

        var roll = ctx.Random.NextDouble() * total;
        foreach (var (kind, weight) in eligible)
        {
            if (roll < weight)
            {
                return kind;
            }

            roll -= weight;
        }

        return eligible[^1].Kind;
    }

    /// <summary>The next demand is due after the cadence's interval for a town this size, with jitter.</summary>
    private static void Schedule(SimContext ctx)
    {
        var cfg = ctx.Config.Demands;
        var spread = 1 + (cfg.IntervalJitter * ((2 * ctx.Random.NextDouble()) - 1));
        var years = cfg.IntervalYears(ctx.State.Villagers.Count) * spread;
        ctx.State.NextDemandTick = ctx.Tick + Math.Max(1, (long)Math.Round(years * ctx.Clock.TicksPerYear));
    }

    private static void Open(SimContext ctx, Demand demand)
    {
        ctx.State.Demands.Add(demand);
        ctx.Publish(new DemandRaised(ctx.Tick, demand.Id, demand.KindId, demand.SubjectId, demand.Title, demand.Speech));
    }

    /// <summary>Drops demands that can no longer be answered (unjudged) and applies the default to the overdue ones.</summary>
    private static void CloseOld(SimContext ctx)
    {
        var open = ctx.State.Demands.Open;
        for (var i = 0; i < open.Count; i++)
        {
            var demand = open[i];
            var kind = DemandKinds.Of(demand);
            var moot = kind.IsMoot(ctx, demand);
            if (!moot && ctx.Tick < demand.ExpiresTick)
            {
                continue;
            }

            open.RemoveAt(i--);
            if (!moot && kind.Apply(ctx, demand, demand.Default, silent: true) is { } resolution)
            {
                var outcome = demand.KindId == Petition.KindName || resolution.Outcome.Length == 0
                    ? resolution.Outcome
                    : $"{ctx.Config.Demands.SilentText} {resolution.Outcome}";
                ctx.Publish(new DemandTimedOut(ctx.Tick, demand.Id, demand.KindId, resolution.OptionId, resolution.Judgment, outcome));
            }
            else
            {
                ctx.Publish(new DemandDropped(ctx.Tick, demand.Id, demand.KindId));
            }
        }
    }
}
