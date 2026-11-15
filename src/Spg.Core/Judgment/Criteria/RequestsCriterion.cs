namespace Spg.Core.Judgment.Criteria;

/// <summary>
/// Listening: answering those in real need scores, ignoring them costs, and granting what was not deserved costs
/// too – so neither "always yes" nor "always no" is the good answer. Generic: any game where someone asks the
/// judged player for things can log requests and reuse it.
/// </summary>
public sealed class RequestsCriterion(RequestsConfig config) : IVerdictCriterion
{
    public string Id => "listening";

    public CriterionResult Evaluate(IRunRecord run)
    {
        var requests = run.Log.OfKind(config.RequestKind).ToList();
        if (requests.Count < config.MinRequests)
        {
            // Nothing to judge: abstain, so short runs are scored exactly as if nobody could pray.
            return new CriterionResult(Id, 0, 0, []);
        }

        var deserved = requests.Where(r => r.HasTag(config.DeservedTag)).ToList();
        var undeserved = requests.Where(r => r.HasTag(config.UndeservedTag)).ToList();
        var answered = deserved.Count(r => r.HasTag(config.GrantedTag));
        var indulged = undeserved.Count(r => r.HasTag(config.GrantedTag));
        var deaf = deserved.Count - answered;

        var deafShare = deserved.Count == 0 ? 0 : deaf / (double)deserved.Count;
        var needTerm = deserved.Count == 0 ? 0 : (answered - deaf) / (double)deserved.Count;
        var whimTerm = undeserved.Count == 0 ? 0 : config.UndeservedPenalty * indulged / undeserved.Count;
        var score = Math.Clamp(needTerm - whimTerm, -1, 1);

        var good = answered > 0 ? ReasonText.Format(config.AnsweredText, ("count", answered), ("total", deserved.Count)) : null;
        var soft = indulged > 0 ? ReasonText.Format(config.IndulgedText, ("count", indulged), ("total", undeserved.Count)) : null;
        var hard = deaf > 0 ? ReasonText.Format(config.DeafText, ("count", deaf), ("total", deserved.Count)) : null;

        // Lead with what decided the score: the failings when it is negative, the answered requests otherwise.
        string?[] ordered = score >= 0 ? [good, soft, hard] : whimTerm > deafShare ? [soft, hard, good] : [hard, soft, good];
        var reasons = ordered.Where(r => r is not null).Select(r => r!).ToList();
        if (reasons.Count == 0)
        {
            reasons.Add(ReasonText.Format(config.RefusedText, ("count", undeserved.Count), ("total", requests.Count)));
        }

        return new CriterionResult(Id, score, config.Weight, reasons);
    }
}
