namespace Spg.Core.Judgment;

/// <summary>One criterion in the Verdict's closing lines: the same subject reads differently as a reproach and as praise.</summary>
public sealed record ClosingPhrase(string Against, string For);
