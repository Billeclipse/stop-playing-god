using Spg.Core.Config;
using Spg.Core.Model;

namespace Spg.Core.Laws;

/// <summary>Everyone awake attends worship at the daily worship hour; faith grows over time.</summary>
public sealed class WorshipLaw : ILawRule
{
    public LawId Id => LawId.Worship;

    public LawRuleConfig Weights(LawsConfig laws) => laws.Worship;

    public bool IsRelevant(SimContext ctx, Villager v) =>
        v.Activity is not (Activity.Sleep or Activity.Eat or Activity.Reproduce) &&
        ctx.Clock.CoversHour(ctx.Tick, ctx.Config.Laws.WorshipHour);

    public void Obey(SimContext ctx, Villager v) => v.Activity = Activity.Worship;
}
