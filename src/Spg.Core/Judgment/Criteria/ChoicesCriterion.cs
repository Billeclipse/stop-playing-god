namespace Spg.Core.Judgment.Criteria;

/// <summary>
/// Conscience (docs/design-v0.2.md §2.2): every choice put to the player – answered or left to the default – is
/// right, wrong or neutral by the facts of the moment. Score = (right − wrong) / choices, in [−1, 1]; silence is judged
/// like any answer. No option is right everywhere, so neither "always X" nor "always silent" is the good answer.
/// Generic: any game that puts choices to the judged player can log them and reuse it.
/// </summary>
public sealed class ChoicesCriterion(ChoicesConfig config) : IVerdictCriterion
{
    public string Id => "conscience";

    public CriterionResult Evaluate(IRunRecord run)
    {
        var choices = run.Log.OfKind(config.ChoiceKind).ToList();
        if (choices.Count < config.MinChoices)
        {
            // Too few to judge: abstain, so a short run is scored as if nothing had been asked.
            return new CriterionResult(Id, 0, 0, []);
        }

        var right = choices.Count(c => c.HasTag(config.RightTag));
        var wrong = choices.Count(c => c.HasTag(config.WrongTag));
        var silent = choices.Count(c => c.HasTag(config.SilentTag));
        var score = Math.Clamp((right - wrong) / (double)choices.Count, -1, 1);

        var reasons = new List<string>
        {
            score >= 0
                ? ReasonText.Format(config.RightText, ("count", right), ("total", choices.Count))
                : ReasonText.Format(config.WrongText, ("count", wrong), ("total", choices.Count)),
        };

        // The sharpest example of what decided it: the most frequent (subject, tag) pair in the score's direction.
        var tag = score >= 0 ? config.RightTag : config.WrongTag;
        var sharpest = choices.Where(c => c.HasTag(tag) && c.Subject is not null)
            .GroupBy(c => c.Subject!)
            .OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
            .FirstOrDefault(g => config.SubjectTexts.ContainsKey($"{g.Key}.{tag}"));
        if (sharpest is not null)
        {
            reasons.Add(ReasonText.Format(config.SubjectTexts[$"{sharpest.Key}.{tag}"], ("count", sharpest.Count())));
        }

        if (silent > 0)
        {
            reasons.Add(ReasonText.Format(config.SilentText, ("count", silent), ("total", choices.Count)));
        }

        return new CriterionResult(Id, score, config.Weight, reasons);
    }
}
