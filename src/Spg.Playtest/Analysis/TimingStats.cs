namespace Spg.Playtest.Analysis;

/// <summary>Seconds from a card appearing to its answer, for one group of cards (all, one kind or one speed), on both clocks.</summary>
/// <param name="Label">"all", a kind ("trial") or a speed name ("Normal").</param>
/// <param name="Wall">Real seconds, paused time included.</param>
/// <param name="Unpaused">Real seconds while time ran – the clock the pressure model uses.</param>
public sealed record TimingStats(string Label, int Count, Percentiles? Wall, Percentiles? Unpaused);
