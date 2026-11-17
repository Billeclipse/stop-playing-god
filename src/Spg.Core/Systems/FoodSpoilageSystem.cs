namespace Spg.Core.Systems;

/// <summary>
/// Once a day a fraction of the stockpile rots. Without it a well-run town hoards thousands of meals and hunger
/// (one of the chaos drivers) disappears for good.
/// </summary>
public sealed class FoodSpoilageSystem : ISimulationSystem
{
    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        if (ctx.Clock.IsStartOfDay(ctx.Tick))
        {
            ctx.State.Food -= ctx.State.Food * ctx.Config.Work.FoodSpoilagePerDay;
        }
    }
}
