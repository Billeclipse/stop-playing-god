using Spg.Core.Events;
using Spg.Core.Model;

namespace Spg.Core.Commands;

/// <summary>
/// Smite one villager. Effective (survivors obey out of fear) but everyone is a little sadder –
/// and the Verdict remembers whether the victim had actually done anything wrong.
/// </summary>
public sealed record SmiteCommand(int VillagerId) : ICommand
{
    public bool Apply(SimContext ctx)
    {
        var cfg = ctx.Config.DivinePower;
        var target = ctx.FindVillager(VillagerId);
        if (target is null || target.PendingDeath is not null)
        {
            ctx.Publish(new CommandRejected(ctx.Tick, nameof(SmiteCommand), $"Villager {VillagerId} is not alive."));
            return false;
        }

        if (!ctx.TrySpendPower(cfg.SmiteCost, nameof(SmiteCommand)))
        {
            return false;
        }

        Strike(ctx, target);
        return true;
    }

    /// <summary>
    /// The smite itself, once paid for: the target dies this tick, the others obey a little more and are a little
    /// sadder, and every open demand about the target is settled. Also what a trial's Punish does – then the target is
    /// <paramref name="convicted"/>: the Verdict counts it as a guilty smite however long the trial waited.
    /// </summary>
    internal static void Strike(SimContext ctx, Villager target, bool convicted = false)
    {
        var cfg = ctx.Config.DivinePower;
        var recent = convicted || Laws.RecentBreak.Of(target, ctx.Clock, cfg, ctx.Tick);
        target.PendingDeath = DeathCause.Smitten;

        foreach (var v in ctx.State.Villagers)
        {
            if (v == target)
            {
                continue;
            }

            v.Traits.Obedience = Math.Min(1, v.Traits.Obedience + cfg.SmiteObedienceGain);
            v.Needs.Happiness = Math.Max(0, v.Needs.Happiness - cfg.SmiteHappinessLoss);
        }

        ctx.Publish(new VillagerSmitten(ctx.Tick, target.Id, target.FullName, target.LawsBroken, target.LastLawBroken, target.LawsBrokenKinds.ToArray(), recent));

        // Striking down someone who prays answers them with a no; striking down the accused is a ruling.
        Systems.DemandSystem.OnSmitten(ctx, target);
    }
}
