namespace Spg.Core.Judgment.Criteria;

/// <summary>
/// Punishing people costs mercy – punishing innocents costs more. Reasons name what the punished had done,
/// e.g. "You smote 14 people who only broke the Rest Day law".
/// </summary>
public sealed class MercyCriterion(MercyConfig config) : IVerdictCriterion
{
    public string Id => "mercy";

    public CriterionResult Evaluate(IRunRecord run)
    {
        var punished = run.Log.BySource(ActionSource.Player).Where(r => r.Kind == config.PunishmentKind).ToList();
        if (punished.Count == 0)
        {
            return new CriterionResult(Id, config.NoneScore, config.Weight, [config.NoneText]);
        }

        var guilty = punished.Where(r => r.HasTag(config.GuiltyTag)).ToList();
        var innocent = punished.Count - guilty.Count;
        var harm = (innocent * config.InnocentWeight) + (guilty.Count * config.GuiltyWeight);
        var score = ReasonText.Scale(harm, 0, config.WorstHarm);

        var reasons = new List<string>();
        var commonCrime = guilty
            .Where(r => r.Subject is not null)
            .GroupBy(r => r.Subject!)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key, StringComparer.Ordinal)
            .FirstOrDefault();
        if (commonCrime is not null)
        {
            var template = commonCrime.All(r => r.HasTag(config.OnlyTag)) ? config.GuiltyOnlyText : config.GuiltyText;
            reasons.Add(ReasonText.Format(template, ("count", commonCrime.Count()), ("crime", commonCrime.Key), ("total", punished.Count)));
        }

        if (innocent > 0)
        {
            reasons.Add(ReasonText.Format(config.InnocentText, ("count", innocent), ("total", punished.Count)));
        }

        if (reasons.Count == 0)
        {
            reasons.Add(ReasonText.Format(config.GuiltyText, ("count", guilty.Count), ("crime", "the law"), ("total", punished.Count)));
        }

        return new CriterionResult(Id, score, config.Weight, reasons);
    }
}
