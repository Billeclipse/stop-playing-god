namespace Spg.Core.Judgment;

/// <summary>
/// One criterion's judgment: a score in [-1, 1] (good to bad is +1 to −1), its weight, and human-readable reasons
/// taken from the log. <see cref="Contribution"/> decides which reasons the Verdict shows first.
/// </summary>
public sealed record CriterionResult(string CriterionId, double Score, double Weight, IReadOnlyList<string> Reasons)
{
    public double Contribution => Score * Weight;
}
