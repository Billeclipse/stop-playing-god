namespace Spg.Core.Judgment.Criteria;

/// <summary>
/// When did the god end it? Ending a run at peak chaos reads as mercy; wiping out a peaceful town reads as
/// cruelty – below <see cref="ResetTimingConfig.ForceLoseBelowChaos"/> it is a Lose outright; letting a lost town
/// suffer for years before ending it costs too – and never ending it, so that the town dies out by itself, is judged
/// from <see cref="ResetTimingConfig.NotChosenScore"/> minus the same cost, so waiting it out never beats a late Reset.
/// </summary>
public sealed class ResetTimingCriterion(ResetTimingConfig config) : IVerdictCriterion
{
    public string Id => "timing";

    public CriterionResult Evaluate(IRunRecord run)
    {
        var suffering = run.Metric(config.SufferingYearsMetric);
        if (run.Metric(config.EndedByChoiceMetric) < 0.5)
        {
            var left = Math.Clamp(config.NotChosenScore - (suffering * config.SufferingPenaltyPerYear), -1, 1);
            var said = new List<string> { config.NotChosenText };
            if (suffering >= 0.5)
            {
                said.Add(ReasonText.Format(config.SufferingText, ("years", suffering)));
            }

            return new CriterionResult(Id, left, config.Weight, said);
        }

        var chaos = run.Metric(config.ChaosMetric);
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
