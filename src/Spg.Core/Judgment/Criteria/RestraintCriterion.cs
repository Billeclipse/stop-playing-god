namespace Spg.Core.Judgment.Criteria;

/// <summary>Fewer interventions per in-game year score higher. The best god may be the one who barely acted.</summary>
public sealed class RestraintCriterion(RestraintConfig config) : IVerdictCriterion
{
    public string Id => "restraint";

    public CriterionResult Evaluate(IRunRecord run)
    {
        var acts = InterventionCounter.Acts(run.Log, config.InterventionKinds.ToList(), config.MergedKinds.ToList());
        var count = acts.Count;
        var years = Math.Max(config.MinYears, run.DurationYears);
        var rate = count / years;
        var score = ReasonText.Scale(rate, config.BestPerYear, config.WorstPerYear);

        var template = count == 0 ? config.NoneText
            : score < 0 ? config.HighText
            : count <= config.LowMaxCount ? config.LowText
            : config.MidText;
        var reason = ReasonText.Format(
            template,
            ("count", count),
            ("years", run.DurationYears),
            ("rate", rate),
            ("mostly", Dominant(acts)));
        return new CriterionResult(Id, score, config.Weight, [reason]);
    }

    /// <summary>", most often by smiting" when one kind makes up enough of the acts; otherwise empty.</summary>
    private string Dominant(IReadOnlyList<ActionRecord> acts)
    {
        if (acts.Count < 2)
        {
            return string.Empty;
        }

        var top = acts
            .GroupBy(a => a.Kind)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key, StringComparer.Ordinal)
            .First();
        // Strictly more than the share: a tie (1 bless + 1 smite) names nothing.
        if (top.Count() <= config.DominantShare * acts.Count)
        {
            return string.Empty;
        }

        var phrase = config.KindPhrases.TryGetValue(top.Key, out var p) ? p : top.Key;
        return ReasonText.Format(config.DominantText, ("phrase", phrase));
    }
}
