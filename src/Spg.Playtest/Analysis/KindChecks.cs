namespace Spg.Playtest.Analysis;

/// <summary>
/// The check loop for one kind of card: how often the player looked up the deciding facts (Find, inspecting the subject,
/// hovering their house) before answering, how long that took, and whether checking led to right answers.
/// <see cref="Measurable"/> is false for strangers: their facts are always on the top bar, so a check leaves no trace.
/// </summary>
/// <param name="RightWithCheck">Right answers (a granted need for prayers) among the answers that had a check.</param>
/// <param name="WrongWithCheck">Wrong answers (a granted whim for prayers) among the answers that had a check; the rest were neutral.</param>
/// <param name="RightWithoutCheck">Right answers among the answers without a check.</param>
/// <param name="CheckToAnswer">Seconds (unpaused) from the first check to the answer.</param>
public sealed record KindChecks(string Kind, bool Measurable, int Answered, int WithCheck, int RightWithCheck, int WrongWithCheck, int RightWithoutCheck,
    int WrongWithoutCheck, Percentiles? CheckToAnswer);
