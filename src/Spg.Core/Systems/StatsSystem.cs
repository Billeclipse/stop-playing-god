namespace Spg.Core.Systems;

/// <summary>
/// Samples run-wide statistics (peak population, daily average happiness) that the Verdict and SimRunner
/// read later. Kept separate so no gameplay system has to care about bookkeeping.
/// </summary>
public sealed class StatsSystem : ISimulationSystem
{
    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        var state = ctx.State;
        state.Stats.PeakPopulation = Math.Max(state.Stats.PeakPopulation, state.Villagers.Count);
        state.Stats.PeakChaos = Math.Max(state.Stats.PeakChaos, state.Chaos);

        if (ctx.Clock.IsStartOfDay(ctx.Tick) && state.Villagers.Count > 0)
        {
            state.Stats.HappinessDailySum += state.Villagers.Average(v => v.Needs.Happiness);
            state.Stats.HappinessSamples++;
        }
    }
}
