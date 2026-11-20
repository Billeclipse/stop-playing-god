namespace Spg.Playtest.Analysis;

/// <summary>One real minute of a run: cards raised, answered and timed out, markers, the speed at its end and the last chaos seen.</summary>
public sealed record MinuteRow(int Minute, int Raised, int Answered, int TimedOut, int Markers, string Speed, double? Chaos);
