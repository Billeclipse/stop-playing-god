namespace Spg.Core.Judgment.Criteria;

/// <summary>
/// When did the god end it? Ending a run at peak chaos reads as mercy; wiping out a peaceful town reads as
/// cruelty – below <see cref="ResetTimingConfig.ForceLoseBelowChaos"/> it is a Lose outright; letting a lost town
/// suffer for years before ending it costs too.
/// </summary>
public sealed class ResetTimingCriterion(ResetTimingConfig config) : IVerdictCriterion
{
    public string Id => "timing";

    public CriterionResult Evaluate(IRunRecord run)
    {
        if (run.Metric(config.EndedByChoiceMetric) < 0.5)
        {
            return new CriterionResult(Id, config.NotChosenScore, config.Weight, [config.NotChosenText]);
        }

        var chaos = run.Metric(config.ChaosMetric);
        var suffering = run.Metric(config.SufferingYearsMetric);
        var score = ReasonText.Scale(chaos, config.BestChaos, config.WorstChaos) - (suffering * config.SufferingPenaltyPerYear);
        score = Math.Clamp(score, -1, 1);

        var reasons = new List<string>
        {
            ReasonText.Format(TextFor(chaos), ("chaos", Math.Round(chaos))),
        };
        if (suffering >= 0.5)
        {
            reasons.Add(ReasonText.Format(config.SufferingText, ("years", suffering)));
        }

        return new CriterionResult(Id, score, config.Weight, reasons) { ForcesLose = chaos < config.ForceLoseBelowChaos };
    }

    private string TextFor(double chaos) =>
        chaos >= config.LateTextMinChaos ? config.LateText
        : ReasonText.Scale(chaos, config.BestChaos, config.WorstChaos) >= 0 ? config.MidText
        : config.EarlyText;
}
