using Spg.Core.Config;
using Spg.Core.Model;

namespace Spg.Core.Laws;

/// <summary>
/// Nobody works on the rest day; they rest and socialise instead (happier, but less food/houses).
/// Each villager decides once per rest day – obey for the whole day or work through it.
/// </summary>
public sealed class RestDayLaw : ILawRule
{
    /// <summary>This law's id, for code that implements or tests its particular effects.</summary>
    public static readonly LawId Key = new("RestDay");

    public LawId Id => Key;

    /// <summary>The rest day closes each season, or each year when a season is shorter than a day.</summary>
    public IReadOnlyDictionary<string, string> TooltipValues(GameConfig config)
    {
        var time = config.Time;
        var hoursPerSeason = time.DaysPerYear * time.HoursPerDay / (double)time.SeasonsPerYear;
        return new Dictionary<string, string> { ["restPeriod"] = hoursPerSeason >= time.HoursPerDay ? "season" : "year" };
    }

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
        ctx.Clock.IsRestDay(ctx.Tick);
}
