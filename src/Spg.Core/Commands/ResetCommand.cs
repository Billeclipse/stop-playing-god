using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Systems;

namespace Spg.Core.Commands;

/// <summary>THE RESET: everyone dies at once and the run ends. Always available, always free.</summary>
public sealed record ResetCommand : ICommand
{
    public bool Apply(SimContext ctx)
    {
        var state = ctx.State;
        var happiness = state.Villagers.Count == 0 ? 0 : state.Villagers.Average(v => v.Needs.Happiness);
        state.Reset = new ResetRecord(ctx.Tick, state.Villagers.Count, state.Chaos, happiness);
        ctx.Publish(new ResetInvoked(ctx.Tick, state.Villagers.Count, state.Chaos, happiness));

        foreach (var v in state.Villagers)
        {
            v.PendingDeath = DeathCause.Reset;
        }

        DeathSystem.ResolvePendingDeaths(ctx);
        ctx.EndRun(RunEndReason.Reset);
        return true;
    }
}
