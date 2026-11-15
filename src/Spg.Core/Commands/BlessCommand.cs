using Spg.Core.Events;
using Spg.Core.Model;

namespace Spg.Core.Commands;

/// <summary>Bless an area: food appears in the stockpile and villagers nearby become happier.</summary>
public sealed record BlessCommand(TilePos Centre) : ICommand
{
    public bool Apply(SimContext ctx)
    {
        var cfg = ctx.Config.DivinePower;
        if (!ctx.TrySpendPower(cfg.BlessCost, nameof(BlessCommand)))
        {
            return false;
        }

        Give(ctx, Centre, asked: false);
        return true;
    }

    /// <summary>The blessing itself, without the cost (a granted food prayer pays for it and gives the same).</summary>
    internal static void Give(SimContext ctx, TilePos centre, bool asked)
    {
        var cfg = ctx.Config.DivinePower;
        var food = cfg.BlessFood + (cfg.BlessFoodPerVillager * ctx.State.Villagers.Count);
        ctx.State.Food += food;
        ctx.State.Unrest = Math.Max(0, ctx.State.Unrest - cfg.BlessUnrestRelief);
        var touched = 0;
        foreach (var v in ctx.VillagersNear(centre, cfg.BlessRadius))
        {
            v.Needs.Happiness = Math.Min(100, v.Needs.Happiness + cfg.BlessHappiness);
            touched++;
        }

        ctx.Publish(new BlessingGiven(ctx.Tick, centre, touched, food, asked));
    }
}
