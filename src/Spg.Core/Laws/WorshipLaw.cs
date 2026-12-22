using System.Globalization;
using Spg.Core.Config;
using Spg.Core.Model;

namespace Spg.Core.Laws;

/// <summary>Everyone awake attends worship at the daily worship hour; faith grows over time.</summary>
public sealed class WorshipLaw : ILawRule
{
    /// <summary>This law's id, for code that implements or tests its particular effects.</summary>
    public static readonly LawId Key = new("Worship");

    public LawId Id => Key;

    public IReadOnlyDictionary<string, string> TooltipValues(GameConfig config) =>
        new Dictionary<string, string> { ["worshipHour"] = config.Laws.WorshipHour.ToString("00", CultureInfo.InvariantCulture) };

    public bool IsRelevant(SimContext ctx, Villager v) =>
        v.Activity is not (Activity.Sleep or Activity.Eat or Activity.Reproduce or Activity.Mourn) &&
        ctx.Clock.CoversHour(ctx.Tick, ctx.Config.Laws.WorshipHour);

    public void Obey(SimContext ctx, Villager v) => v.Activity = Activity.Worship;
}
