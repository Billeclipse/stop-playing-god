using Spg.Core.Events;
using Spg.Core.Model;

namespace Spg.Core.Commands;

/// <summary>
/// Decree: enable or disable a law. Free, but erratic decrees cost faith – each change within a short time of
/// another costs everyone a little more faith. Several changes in the same command batch (one tick, or one pause) count as one decree.
/// </summary>
public sealed record SetLawCommand(LawId Law, bool Enabled) : ICommand
{
    public bool Apply(SimContext ctx)
    {
        var state = ctx.State;
        if (ctx.Config.Laws.Find(Law) is null)
        {
            ctx.Publish(new CommandRejected(ctx.Tick, nameof(SetLawCommand), $"There is no law called {Law}."));
            return false;
        }

        if (state.IsLawActive(Law) == Enabled)
        {
            ctx.Publish(new CommandRejected(ctx.Tick, nameof(SetLawCommand), $"{Law} is already {(Enabled ? "active" : "inactive")}."));
            return false;
        }

        if (Enabled)
        {
            state.ActiveLaws.Add(Law);
            state.ActiveLaws.Sort();
        }
        else
        {
            state.ActiveLaws.Remove(Law);
        }

        var faithLost = 0.0;
        if (state.LastLawChangeBatch != state.CommandBatch)
        {
            faithLost = ctx.Config.Laws.FaithLossPerRecentChange * state.LawChangePressure;
            state.LawChangePressure += 1;
            state.LastLawChangeBatch = state.CommandBatch;
            foreach (var v in state.Villagers)
            {
                v.Traits.Faith = Math.Max(0, v.Traits.Faith - faithLost);
            }
        }

        ctx.Publish(new LawChanged(ctx.Tick, Law, Enabled, faithLost, state.CommandBatch));
        return true;
    }
}
