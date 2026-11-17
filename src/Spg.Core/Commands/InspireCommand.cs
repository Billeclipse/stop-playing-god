using Spg.Core.Events;
using Spg.Core.Model;

namespace Spg.Core.Commands;

/// <summary>Inspire an area: villagers nearby are more obedient for a while.</summary>
public sealed record InspireCommand(TilePos Centre) : ICommand
{
    public bool Apply(SimContext ctx)
    {
        var cfg = ctx.Config.DivinePower;
        if (!ctx.TrySpendPower(cfg.InspireCost, nameof(InspireCommand)))
        {
            return false;
        }

        var until = ctx.Hour + (long)cfg.InspireDurationHours;
        ctx.State.Unrest = Math.Max(0, ctx.State.Unrest - cfg.InspireUnrestRelief);
        var touched = 0;
        foreach (var v in ctx.VillagersNear(Centre, cfg.InspireRadius))
        {
            v.InspiredUntilHour = Math.Max(v.InspiredUntilHour, until);
            touched++;
        }

        ctx.Publish(new InspirationGiven(ctx.Tick, Centre, touched));
        return true;
    }
}
