namespace Spg.Core.Systems;

/// <summary>Divine Power regenerates from the villagers' faith (plus a trickle), up to a cap.</summary>
public sealed class DivinePowerSystem : ISimulationSystem
{
    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        var cfg = ctx.Config.DivinePower;
        var faith = 0.0;
        foreach (var v in ctx.State.Villagers)
        {
            faith += v.Traits.Faith;
        }

        var regen = (cfg.BaseRegenPerHour + (faith * cfg.RegenPerFaithPerHour)) * ctx.HoursPerTick;
        ctx.State.DivinePower = Math.Min(cfg.Max, ctx.State.DivinePower + regen);
    }
}
