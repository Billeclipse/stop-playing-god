using Spg.Core.Events;
using Spg.Core.Model;

namespace Spg.Core.Commands;

/// <summary>
/// Inspire one villager instead of an area: cheaper, and part of the obedience stays, so through their friends it moves a
/// whole circle in time. A miracle like any other for the Verdict.
/// </summary>
public sealed record InspireVillagerCommand(int VillagerId) : ICommand
{
    public bool Apply(SimContext ctx)
    {
        if (ctx.FindVillager(VillagerId) is not { PendingDeath: null } target)
        {
            ctx.Publish(new CommandRejected(ctx.Tick, nameof(InspireVillagerCommand), $"Villager {VillagerId} is not alive."));
            return false;
        }

        if (!ctx.TrySpendPower(ctx.Config.DivinePower.InspireOneCost, nameof(InspireVillagerCommand)))
        {
            return false;
        }

        Give(ctx, target);
        return true;
    }

    /// <summary>The inspiration itself, once paid for (a ringleader's card pays the same and does the same).</summary>
    internal static void Give(SimContext ctx, Villager target)
    {
        var cfg = ctx.Config.DivinePower;
        target.InspiredUntilHour = Math.Max(target.InspiredUntilHour, ctx.Hour + (long)cfg.InspireDurationHours);
        target.Traits.Obedience = Math.Min(1, target.Traits.Obedience + cfg.InspireOneObedience);
        ctx.Publish(new InspirationGiven(ctx.Tick, target.Tile, 1, target.Id));
    }
}
