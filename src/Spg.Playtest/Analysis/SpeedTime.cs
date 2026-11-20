namespace Spg.Playtest.Analysis;

/// <summary>Real seconds spent at one speed ("Paused" included).</summary>
public sealed record SpeedTime(string Speed, double Seconds);
