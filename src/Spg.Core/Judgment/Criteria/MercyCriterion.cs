namespace Spg.Core.Judgment.Criteria;

/// <summary>
/// Punishing people costs mercy – punishing innocents costs more. A god who never punished starts at
/// <see cref="MercyConfig.NoneScore"/> and every punishment only takes away from that: no smite can ever score better
/// than none. The reason names what the punished had done, e.g. "You smote 14 people who only broke the Rest Day law"; the
/// innocent are never left to a second reason, which a short list drops (D136).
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
        var score = Score(harm);

        var span = punished.Any(r => !r.HasTag(config.GuiltyTag) && r.Value > 0) ? config.SpanText : string.Empty;
        var reasons = new List<string>();
        var commonCrime = guilty
            .Where(r => r.Subject is not null)
            .GroupBy(r => r.Subject!)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key, StringComparer.Ordinal)
            .FirstOrDefault();
        if (innocent > 0 && guilty.Count > 0)
        {
            // One law is named only if it is true of all the guilty.
            var template = commonCrime?.Count() != guilty.Count ? config.MixedLawsText
                : guilty.All(r => r.HasTag(config.OnlyTag)) ? config.MixedOnlyText
                : config.MixedText;
            reasons.Add(ReasonText.Format(template, ("total", punished.Count), ("innocent", innocent), ("span", span), ("count", guilty.Count), ("crime", commonCrime?.Key ?? string.Empty)));
        }
        else if (commonCrime is not null)
        {
            var template = commonCrime.All(r => r.HasTag(config.OnlyTag)) ? config.GuiltyOnlyText : config.GuiltyText;
            reasons.Add(ReasonText.Format(template, ("count", commonCrime.Count()), ("crime", commonCrime.Key), ("total", punished.Count)));
        }
        else if (innocent > 0)
        {
            reasons.Add(ReasonText.Format(config.InnocentText, ("count", innocent), ("span", span), ("total", punished.Count)));
        }

        if (reasons.Count == 0)
        {
            reasons.Add(ReasonText.Format(config.GuiltyText, ("count", guilty.Count), ("crime", "the law"), ("total", punished.Count)));
        }

        return new CriterionResult(Id, score, config.Weight, reasons);
    }

    /// <summary>Falls in a straight line from <see cref="MercyConfig.NoneScore"/> at no harm to −1 at <see cref="MercyConfig.WorstHarm"/>.</summary>
    private double Score(double harm)
    {
        var share = Math.Clamp(harm / config.WorstHarm, 0, 1);
        return config.NoneScore - ((config.NoneScore + 1) * share);
    }
}
