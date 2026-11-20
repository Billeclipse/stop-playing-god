namespace Spg.Playtest.Analysis;

/// <summary>One card that timed out: when, of what kind, why (its class) and how busy the moment was.</summary>
/// <param name="Class">"never hovered", "hovered, not checked", "checked, not answered" or "hovered (check not measurable)".</param>
public sealed record TimeoutDetail(double Wall, int DemandId, string Kind, string Class, int CardsOpen, string Speed);
