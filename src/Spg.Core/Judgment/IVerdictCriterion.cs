namespace Spg.Core.Judgment;

/// <summary>
/// One hidden yardstick (restraint, mercy, …). Criteria are independent and weighted by config, so designers can
/// add, remove or re-weight them without touching the evaluator.
/// </summary>
public interface IVerdictCriterion
{
    /// <summary>Stable id used in config (weights, titles).</summary>
    string Id { get; }

    CriterionResult Evaluate(IRunRecord run);
}
