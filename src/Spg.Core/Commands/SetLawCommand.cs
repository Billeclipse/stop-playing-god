using Spg.Core.Events;
using Spg.Core.Model;

namespace Spg.Core.Commands;

/// <summary>
/// Decree: enable or disable a law. Free, but erratic decrees cost faith – each change within a short time of
/// another costs everyone a little more faith. Several changes in the same command batch (one tick, or one pause) count as one decree.
/// </summary>
public sealed record SetLawCommand(LawId Law, bool Enabled) : ICommand
{
    public bool Apply(SimContext ctx) => Change(ctx, Law, Enabled, asked: false);

    /// <summary>The decree itself; <paramref name="asked"/> marks one that answers a prayer.</summary>
    internal static bool Change(SimContext ctx, LawId law, bool enabled, bool asked)
    {
        var state = ctx.State;
        if (ctx.Config.Laws.Find(law) is null)
        {
            ctx.Publish(new CommandRejected(ctx.Tick, nameof(SetLawCommand), $"There is no law called {law}."));
            return false;
        }

        if (state.IsLawActive(law) == enabled)
        {
            ctx.Publish(new CommandRejected(ctx.Tick, nameof(SetLawCommand), $"{ctx.Config.Laws.Get(law).Name} is {(enabled ? "already law" : "not in force")}."));
            return false;
        }

        if (enabled)
        {
            state.ActiveLaws.Add(law);
            state.ActiveLaws.Sort();
        }
        else
        {
            state.ActiveLaws.Remove(law);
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

        ctx.Publish(new LawChanged(ctx.Tick, law, enabled, faithLost, state.CommandBatch, asked));
        return true;
    }
}
