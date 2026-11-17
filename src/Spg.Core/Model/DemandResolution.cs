namespace Spg.Core.Model;

/// <summary>
/// What applying one option of a demand came to: which option, how the hidden Verdict sees it, and the town's words
/// for the event feed. Returned by a demand kind so the queue can announce it the same way for every kind.
/// </summary>
/// <param name="OptionId">The option that was applied.</param>
/// <param name="Judgment">Conscience's view – never shown during play.</param>
/// <param name="Outcome">Feed line in the town's voice (may be empty when the kind announces itself).</param>
public sealed record DemandResolution(string OptionId, DemandJudgment Judgment, string Outcome);
