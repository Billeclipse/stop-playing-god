namespace Spg.Playtest;

/// <summary>
/// One or more analysed runs, in the order given – the across-runs view puts them side by side. Exists so a host can
/// fill in what only it can compute (the model's predicted miss rate) before rendering.
/// </summary>
public sealed record PlaytestSummary(IReadOnlyList<PlaytestRunSummary> Runs);
