using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.World;

namespace Spg.Core.Systems;

/// <summary>
/// One prophet at a time (docs/design-v0.3.md §B5 #10, D122): each morning the holder keeps the role if they still have the
/// faith and the friends for it; otherwise the most devout grown-up who has both takes it. What they say is a card
/// (<see cref="Spg.Core.Demands.ProphetKind"/>).
/// </summary>
public sealed class ProphetSystem : ISimulationSystem
{
    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        if (!ctx.Clock.IsStartOfDay(ctx.Tick) || (ctx.FindVillager(ctx.State.ProphetId) is { } holder && Roles.CanBeProphet(ctx, holder)))
        {
            return;
        }

        Villager? next = null;
        foreach (var v in ctx.State.Villagers)
        {
            if ((next is null || v.Traits.Faith > next.Traits.Faith) && Roles.CanBeProphet(ctx, v))
            {
                next = v;
            }
        }

        ctx.State.ProphetId = next?.Id;
        if (next is not null)
        {
            ctx.Publish(new ProphetRose(ctx.Tick, next.Id));
        }
    }
}
