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

    /// <summary>Creates an evaluator with the six standard criteria.</summary>
    public static VerdictEvaluator CreateDefault(VerdictConfig config) => new(config,
    [
        new RestraintCriterion(config.Restraint),
        new MercyCriterion(config.Mercy),
        new FairnessCriterion(config.Fairness),
        new WellbeingCriterion(config.Wellbeing),
        new ResetTimingCriterion(config.Timing),
        new RequestsCriterion(config.Listening),
        new ChoicesCriterion(config.Conscience),
    ]);

    public Verdict Evaluate(IRunRecord run)
    {
        var results = _criteria.Select(c => c.Evaluate(run)).ToList();
        var totalWeight = results.Sum(r => r.Weight);
        var score = totalWeight <= 0 ? 0 : results.Sum(r => r.Contribution) / totalWeight;

        var forcing = results.FirstOrDefault(r => r.ForcesLose);
        var outcome = forcing is not null ? VerdictOutcome.Lose
            : score >= _config.WinThreshold ? VerdictOutcome.Win
            : score <= _config.LoseThreshold ? VerdictOutcome.Lose
            : VerdictOutcome.Ambiguous;
        if (forcing is not null)
        {
            // The criterion that decided the Lose names it and speaks first.
            var title = _config.Titles.FirstOrDefault(t => t.Outcome == outcome && t.Criterion == forcing.CriterionId)?.Title ?? _config.LoseTitle;
            return new Verdict(outcome, title, score, PickReasons(results, forcing), results) { Against = Against(outcome, results, forcing), For = For(results) };
        }

        return new Verdict(outcome, PickTitle(outcome, results), score, PickReasons(results, null), results) { Against = Against(outcome, results, null), For = For(results) };
    }

    private string Against(VerdictOutcome outcome, List<CriterionResult> results, CriterionResult? forcing)
    {
        var closing = _config.Closing;
        var ambiguous = outcome == VerdictOutcome.Ambiguous;
        var worst = forcing ?? results.Where(r => r.Contribution < 0 && closing.What.ContainsKey(r.CriterionId)).MinBy(r => r.Contribution);
        return worst is null || !closing.What.TryGetValue(worst.CriterionId, out var phrase)
            ? ambiguous ? closing.TooLittleText : closing.NothingAgainstText
            : ReasonText.Format(ambiguous ? closing.KeptFromWinText : closing.AgainstText, ("what", phrase.Against));
    }

    private string For(List<CriterionResult> results)
    {
        var closing = _config.Closing;
        var best = results.Where(r => r.Contribution > 0 && closing.What.ContainsKey(r.CriterionId)).MaxBy(r => r.Contribution);
        return best is null ? closing.NothingForText : ReasonText.Format(closing.ForText, ("what", closing.What[best.CriterionId].For));
    }

    private string PickTitle(VerdictOutcome outcome, List<CriterionResult> results)
    {
        // Ranked by contribution (score × weight) – the same measure that orders the reasons, so the title always
        // names the criterion the first reasons are about. Win: the biggest positive contribution; Lose and
        // Ambiguous: the biggest negative one (what held the god back). Ties go to the earlier criterion.
        // A criterion that abstained (weight 0) never names the run.
        var voting = results.Where(r => r.Weight > 0).ToList();
        var candidates = voting.Count > 0 ? voting : results;
        var decisive = outcome == VerdictOutcome.Win
            ? candidates.OrderByDescending(r => r.Contribution).First()
            : candidates.OrderBy(r => r.Contribution).First();

        var rule = _config.Titles.FirstOrDefault(t => t.Outcome == outcome && t.Criterion == decisive.CriterionId);
        return rule?.Title ?? outcome switch
        {
            VerdictOutcome.Win => _config.WinTitle,
            VerdictOutcome.Lose => _config.LoseTitle,
            _ => _config.AmbiguousTitle,
        };
    }

    /// <summary>Most decisive criteria first; each criterion's first reason before any second reasons.</summary>
    private List<string> PickReasons(List<CriterionResult> results, CriterionResult? first)
    {
        var ordered = results.OrderByDescending(r => r == first).ThenByDescending(r => Math.Abs(r.Contribution)).ThenBy(r => r.CriterionId, StringComparer.Ordinal).ToList();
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
