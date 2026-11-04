using Spg.Core.Config;
using Spg.Core.Model;

namespace Spg.Core.Laws;

/// <summary>
/// Nobody works on the rest day; they rest and socialise instead (happier, but less food/houses).
/// Each villager decides once per rest day – obey for the whole day or work through it.
/// </summary>
public sealed class RestDayLaw : ILawRule
{
    public LawId Id => LawId.RestDay;

    public LawRuleConfig Weights(LawsConfig laws) => laws.RestDay;

    public bool IsRelevant(SimContext ctx, Villager v) => WantsToWorkOnRestDay(ctx, v);

    public void Obey(SimContext ctx, Villager v)
    {
        v.Activity = Activity.Socialise;
        v.RestDayDecisionDay = ctx.Clock.DayAt(ctx.Tick);
        v.RestDayDefiant = false;
    }

    public void OnBroken(SimContext ctx, Villager v)
    {
        v.RestDayDecisionDay = ctx.Clock.DayAt(ctx.Tick);
        v.RestDayDefiant = true;
    }

    public bool ApplyStandingDecision(SimContext ctx, Villager v)
    {
        if (!WantsToWorkOnRestDay(ctx, v) || v.RestDayDecisionDay != ctx.Clock.DayAt(ctx.Tick))
        {
            return false;
        }

        if (!v.RestDayDefiant)
        {
            v.Activity = Activity.Socialise;
        }

        return true;
    }

    private static bool WantsToWorkOnRestDay(SimContext ctx, Villager v) =>
        v.Activity is Activity.GatherFood or Activity.Build &&
        ctx.Clock.DayOfWeek(ctx.Tick) == ctx.Config.Laws.RestDayOfWeek;
}
