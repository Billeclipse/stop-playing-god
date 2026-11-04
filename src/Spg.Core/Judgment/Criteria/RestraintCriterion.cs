namespace Spg.Core.Judgment.Criteria;

/// <summary>Fewer interventions per in-game year score higher. The best god may be the one who barely acted.</summary>
public sealed class RestraintCriterion(RestraintConfig config) : IVerdictCriterion
{
    public string Id => "restraint";

    public CriterionResult Evaluate(IRunRecord run)
    {
        var count = run.Log.BySource(ActionSource.Player).Count(r => config.InterventionKinds.Contains(r.Kind));
        var years = Math.Max(config.MinYears, run.DurationYears);
        var rate = count / years;
        var score = ReasonText.Scale(rate, config.BestPerYear, config.WorstPerYear);
        var template = score >= 0 ? config.LowText : config.HighText;
        var reason = ReasonText.Format(template, ("count", count), ("years", run.DurationYears), ("rate", rate));
        return new CriterionResult(Id, score, config.Weight, [reason]);
    }
}
