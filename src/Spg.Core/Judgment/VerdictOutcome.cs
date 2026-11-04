namespace Spg.Core.Judgment;

/// <summary>The bottom line of a Verdict. Ambiguous is a real result, not an error.</summary>
public enum VerdictOutcome
{
    Win,
    Ambiguous,
    Lose,
}
