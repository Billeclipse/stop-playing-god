namespace Spg.Core.Judgment.Criteria;

/// <summary>
/// Rules kept steady are fair; rules changed constantly (or reversed soon after) are not. Several rule changes
/// in the same tick count as one decision.
/// </summary>
public sealed class FairnessCriterion(FairnessConfig config) : IVerdictCriterion
{
    public string Id => "fairness";

    public CriterionResult Evaluate(IRunRecord run)
    {
        var changes = run.Log.BySource(ActionSource.Player).Where(r => r.Kind == config.RuleChangeKind).ToList();
        if (changes.Count == 0)
        {
            return new CriterionResult(Id, config.NoRulesScore, config.Weight, [config.NoRulesText]);
        }

        var decisions = changes.Select(r => r.DecisionKey).Distinct().Count();
        var flipFlops = CountFlipFlops(changes, config.FlipFlopYears * run.TicksPerYear);
        var years = Math.Max(config.MinYears, run.DurationYears);
        var rate = (decisions + (flipFlops * config.FlipFlopWeight)) / years;
        var score = ReasonText.Scale(rate, config.BestChangesPerYear, config.WorstChangesPerYear);

        var template = score >= 0 ? config.SteadyText : config.FickleText;
        var reasons = new List<string> { ReasonText.Format(template, ("count", decisions), ("rate", decisions / years)) };
        if (flipFlops > 0)
        {
            reasons.Add(ReasonText.Format(config.FlipFlopText, ("count", flipFlops)));
        }

        return new CriterionResult(Id, score, config.Weight, reasons);
    }

    private static int CountFlipFlops(List<ActionRecord> changes, double windowTicks)
    {
        var flipFlops = 0;
        foreach (var group in changes.Where(c => c.Subject is not null).GroupBy(c => c.Subject))
        {
            ActionRecord? previous = null;
            foreach (var change in group.OrderBy(c => c.Tick))
            {
                if (previous is not null && change.Tick - previous.Tick <= windowTicks)
                {
                    flipFlops++;
                }

                previous = change;
            }
        }

        return flipFlops;
    }
}
