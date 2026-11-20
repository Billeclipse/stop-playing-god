namespace Spg.Playtest.Analysis;

/// <summary>
/// The timeouts of one kind, each classified by what the player had done with the card: never hovered it, hovered but
/// did not check, or checked but did not answer. For strangers a check cannot be seen, so they are never hovered or hovered.
/// </summary>
public sealed record KindTimeouts(string Kind, bool Measurable, int Shown, int TimedOut, int NeverHovered, int HoveredNotChecked,
    int CheckedNotAnswered);
