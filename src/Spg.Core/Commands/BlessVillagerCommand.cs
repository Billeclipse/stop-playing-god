using Spg.Core.Events;

namespace Spg.Core.Commands;

/// <summary>
/// Bless one villager instead of an area: cheaper, no bread, but their whole house rejoices and their mourning ends.
/// A miracle like any other for the Verdict.
/// </summary>
public sealed record BlessVillagerCommand(int VillagerId) : ICommand
{
    public bool Apply(SimContext ctx)
    {
        var cfg = ctx.Config.DivinePower;
        if (ctx.FindVillager(VillagerId) is not { PendingDeath: null } target)
        {
            ctx.Publish(new CommandRejected(ctx.Tick, nameof(BlessVillagerCommand), $"Villager {VillagerId} is not alive."));
            return false;
        }

        if (!ctx.TrySpendPower(cfg.BlessOneCost, nameof(BlessVillagerCommand)))
        {
            return false;
        }

        target.Griefs.Clear();
        target.TempleVisitDue = false;
        var touched = 0;
        foreach (var v in ctx.State.Villagers)
        {
            if (v == target || (target.HomeId is not null && v.HomeId == target.HomeId))
            {
                v.Needs.Happiness = Math.Min(100, v.Needs.Happiness + cfg.BlessOneHappiness);
                touched++;
            }
        }

        ctx.Publish(new BlessingGiven(ctx.Tick, target.Tile, touched, 0, VillagerId: target.Id));
        return true;
    }
}
