namespace Spg.Core.Judgment.Criteria;

/// <summary>How happy people were on average over the whole run (not just at the end).</summary>
public sealed class WellbeingCriterion(WellbeingConfig config) : IVerdictCriterion
{
    public string Id => "wellbeing";

    public CriterionResult Evaluate(IRunRecord run)
    {
        var average = run.Metric(config.Metric);
        var score = ReasonText.Scale(average, config.Best, config.Worst);
        var template = score >= 0 ? config.GoodText : config.BadText;
        return new CriterionResult(Id, score, config.Weight, [ReasonText.Format(template, ("value", Math.Round(average)))]);
    }
}
