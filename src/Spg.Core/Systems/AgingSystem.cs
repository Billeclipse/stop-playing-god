using Spg.Core.Events;
using Spg.Core.Model;

namespace Spg.Core.Systems;

/// <summary>Advances ages and moves villagers through child → adult → elder.</summary>
public sealed class AgingSystem : ISimulationSystem
{
    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        var cfg = ctx.Config.Aging;
        foreach (var v in ctx.State.Villagers)
        {
            v.AgeHours += ctx.HoursPerTick;
            var years = ctx.YearsOld(v);
            var stage = years >= cfg.ElderAgeYears ? LifeStage.Elder
                : years >= cfg.AdultAgeYears ? LifeStage.Adult
                : LifeStage.Child;

            if (stage != v.Stage)
            {
                v.Stage = stage;
                ctx.Publish(new LifeStageChanged(ctx.Tick, v.Id, stage));
            }
        }
    }
}
