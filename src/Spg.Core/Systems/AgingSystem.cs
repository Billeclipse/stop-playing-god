using Spg.Core.Events;
using Spg.Core.Model;

namespace Spg.Core.Systems;

/// <summary>
/// Advances ages and moves villagers through child → adult → elder. Whoever grows up is shaped by the parents still alive
/// (docs/design-v0.3.md §B5 #8): the traits they were born with stay, moved part of the way toward the parents'.
/// </summary>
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
                if (v.Stage == LifeStage.Child)
                {
                    Shape(ctx, v);
                }

                v.Stage = stage;
                ctx.Publish(new LifeStageChanged(ctx.Tick, v.Id, stage));
            }
        }
    }

    private static void Shape(SimContext ctx, Villager v)
    {
        double obedience = 0, faith = 0, greed = 0;
        foreach (var id in (ReadOnlySpan<int?>)[v.MotherId, v.FatherId])
        {
            if (ctx.FindVillager(id) is { PendingDeath: null } parent)
            {
                obedience += parent.Traits.Obedience;
                faith += parent.Traits.Faith;
                greed += parent.Traits.Greed;
                v.RaisedBy.Add(new Upbringer(parent.FullName, parent.LawsBroken > 0));
            }
        }

        if (v.RaisedBy.Count > 0)
        {
            var share = ctx.Config.Traits.UpbringingShare;
            v.Traits.Obedience += ((obedience / v.RaisedBy.Count) - v.Traits.Obedience) * share;
            v.Traits.Faith += ((faith / v.RaisedBy.Count) - v.Traits.Faith) * share;
            v.Traits.Greed += ((greed / v.RaisedBy.Count) - v.Traits.Greed) * share;
        }
    }
}
