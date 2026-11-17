namespace Spg.Core.Model;

/// <summary>
/// One answer a demand card offers, fixed when the demand is raised so hosts can draw the buttons without asking a
/// rule. Exactly one option of a demand is the <see cref="IsDefault"/> – what the town does by itself when the
/// countdown runs out. Some defaults (an unanswered prayer) are not a button: <see cref="Choosable"/> is false.
/// </summary>
/// <param name="Id">Stable id used by <see cref="Commands.AnswerDemandCommand"/> and the Verdict.</param>
/// <param name="Label">Button text.</param>
/// <param name="Cost">Divine Power the option spends (0 for a ruling).</param>
/// <param name="IsDefault">What the town does by itself when the countdown runs out.</param>
/// <param name="Choosable">True when the card shows it as a button.</param>
public sealed record DemandOption(string Id, string Label, double Cost, bool IsDefault, bool Choosable);
