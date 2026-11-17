using Spg.Core.Demands;
using Spg.Core.Events;
using Spg.Core.Model;

namespace Spg.Core.Systems;

/// <summary>
/// The demand queue's clock (docs/design-v0.2.md §2.1). Every tick it drops demands that can no longer be answered,
/// lets the town act by itself on those whose countdown ran out (the default option – judged like an answer), and
/// raises a new demand when one is due and fewer than <c>maxOpen</c> are open. What a demand asks and what each
/// answer does belongs to its <see cref="IDemandKind"/>. A lost town asks for nothing.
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

        var prayers = cfg.Prayer;
        state.NextPetitionTick ??= (long)Math.Round(prayers.FirstAfterYears * ctx.Clock.TicksPerYear);
        if (ctx.Tick < state.NextPetitionTick || state.Villagers.Count < prayers.MinPopulation || state.Demands.Count >= cfg.MaxOpen)
        {
            // Not due yet – or due, but every slot is taken: the demand waits for one.
            return;
        }

        if (DemandKinds.Get(Petition.KindName).Raise(ctx) is { } raised)
        {
            Open(ctx, raised);
            var spread = 1 + (prayers.IntervalJitter * ((2 * ctx.Random.NextDouble()) - 1));
            state.NextPetitionTick = ctx.Tick + Math.Max(1, (long)Math.Round(prayers.MeanIntervalYears * ctx.Clock.TicksPerYear * spread));
        }
        else
        {
            state.NextPetitionTick = ctx.Tick + Math.Max(1, (long)Math.Round(prayers.RetryDays * ctx.Clock.TicksPerDay));
        }
    }

    /// <summary>
    /// Answers <paramref name="demand"/> with <paramref name="option"/> on the god's behalf. False if it could not be
    /// applied now (the rejection is published and the demand stays open).
    /// </summary>
    public static bool Answer(SimContext ctx, Demand demand, DemandOption option)
    {
        if (DemandKinds.Of(demand).Apply(ctx, demand, option, silent: false) is not { } judgment)
        {
            return false;
        }

        ctx.State.Demands.Remove(demand);
        ctx.Publish(new DemandAnswered(ctx.Tick, demand.Id, demand.KindId, option.Id, judgment));
        return true;
    }

    /// <summary>
    /// The god can no longer answer anything – THE RESET falls or the town is lost. Every open demand leaves the queue;
    /// each kind settles what it owes the record (a real need left open counts as refused).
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
            if (DemandKinds.Of(demand).OnSubjectSmitten(ctx, demand, target) is { } judgment)
            {
                ctx.Publish(new DemandAnswered(ctx.Tick, demand.Id, demand.KindId, demand.Default.Id, judgment));
            }
            else
            {
                ctx.Publish(new DemandDropped(ctx.Tick, demand.Id, demand.KindId));
            }
        }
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
            var option = demand.Default;
            if (!moot && kind.Apply(ctx, demand, option, silent: true) is { } judgment)
            {
                ctx.Publish(new DemandTimedOut(ctx.Tick, demand.Id, demand.KindId, option.Id, judgment));
            }
            else
            {
                ctx.Publish(new DemandDropped(ctx.Tick, demand.Id, demand.KindId));
            }
        }
    }
}
