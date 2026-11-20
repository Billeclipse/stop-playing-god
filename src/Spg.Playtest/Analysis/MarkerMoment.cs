namespace Spg.Playtest.Analysis;

/// <summary>One marker the player pressed, with what the moment held and what followed in the next 20 real seconds.</summary>
public sealed record MarkerMoment(double Wall, string Marker, IReadOnlyList<string> OpenKinds, double Chaos, int Population,
    int AnsweredNext20, int TimedOutNext20);
