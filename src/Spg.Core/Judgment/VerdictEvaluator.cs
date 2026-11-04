using Spg.Core.Judgment.Criteria;

namespace Spg.Core.Judgment;

/// <summary>
/// Runs every criterion over a finished run and turns the weighted scores into a <see cref="Verdict"/>:
/// outcome by thresholds, a title from the criterion that mattered most, and the most important reasons.
/// </summary>
public sealed class VerdictEvaluator
{
    private readonly VerdictConfig _config;
    private readonly IReadOnlyList<IVerdictCriterion> _criteria;

    /// <summary>Creates an evaluator with explicit criteria (for reuse with other games).</summary>
    public VerdictEvaluator(VerdictConfig config, IReadOnlyList<IVerdictCriterion> criteria)
    {
        _config = config;
        _criteria = criteria;
    }

    /// <summary>Creates an evaluator with the five standard criteria.</summary>
    public static VerdictEvaluator CreateDefault(VerdictConfig config) => new(config,
    [
        new RestraintCriterion(config.Restraint),
        new MercyCriterion(config.Mercy),
        new FairnessCriterion(config.Fairness),
        new WellbeingCriterion(config.Wellbeing),
        new ResetTimingCriterion(config.Timing),
    ]);

    public Verdict Evaluate(IRunRecord run)
    {
        var results = _criteria.Select(c => c.Evaluate(run)).ToList();
        var totalWeight = results.Sum(r => r.Weight);
        var score = totalWeight <= 0 ? 0 : results.Sum(r => r.Contribution) / totalWeight;

        var outcome = score >= _config.WinThreshold ? VerdictOutcome.Win
            : score <= _config.LoseThreshold ? VerdictOutcome.Lose
            : VerdictOutcome.Ambiguous;

        return new Verdict(outcome, PickTitle(outcome, results), score, PickReasons(results), results);
    }

    private string PickTitle(VerdictOutcome outcome, List<CriterionResult> results)
    {
        // Most extreme score in the outcome's direction; ties go to the earlier criterion (stable sort).
        var decisive = outcome switch
        {
            VerdictOutcome.Win => results.OrderByDescending(r => r.Score).First(),
            VerdictOutcome.Lose => results.OrderBy(r => r.Score).First(),
            _ => results.OrderByDescending(r => Math.Abs(r.Contribution)).First(),
        };

        var rule = _config.Titles.FirstOrDefault(t => t.Outcome == outcome && t.Criterion == decisive.CriterionId);
        return rule?.Title ?? outcome switch
        {
            VerdictOutcome.Win => _config.WinTitle,
            VerdictOutcome.Lose => _config.LoseTitle,
            _ => _config.AmbiguousTitle,
        };
    }

    /// <summary>Most decisive criteria first; each criterion's first reason before any second reasons.</summary>
    private List<string> PickReasons(List<CriterionResult> results)
    {
        var ordered = results.OrderByDescending(r => Math.Abs(r.Contribution)).ThenBy(r => r.CriterionId, StringComparer.Ordinal).ToList();
        var reasons = new List<string>();
        var maxDepth = ordered.Count == 0 ? 0 : ordered.Max(r => r.Reasons.Count);
        for (var depth = 0; depth < maxDepth && reasons.Count < _config.MaxReasons; depth++)
        {
            foreach (var r in ordered)
            {
                if (depth < r.Reasons.Count && reasons.Count < _config.MaxReasons)
                {
                    reasons.Add(r.Reasons[depth]);
                }
            }
        }

        return reasons;
    }
}
