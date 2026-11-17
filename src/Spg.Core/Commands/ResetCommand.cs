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

        // Villagers already doomed this tick (e.g. smitten just before) keep their cause and are not "wiped".
        var wiped = state.Villagers.Where(v => v.PendingDeath is null).ToList();
        var happiness = wiped.Count == 0 ? 0 : wiped.Average(v => v.Needs.Happiness);
        state.Reset = new ResetRecord(ctx.Tick, wiped.Count, state.Chaos, happiness);
        ctx.Publish(new ResetInvoked(ctx.Tick, wiped.Count, state.Chaos, happiness));

        // Whoever was still praying in real need gets no answer now: that is a refusal.
        PetitionSystem.CloseUnanswered(ctx);

        foreach (var v in state.Villagers)
        {
            v.PendingDeath ??= DeathCause.Reset;
        }

        DeathSystem.ResolvePendingDeaths(ctx);
        ctx.EndRun(RunEndReason.Reset);
        return true;
    }
}
