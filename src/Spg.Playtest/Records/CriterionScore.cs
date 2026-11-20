namespace Spg.Playtest.Records;

/// <summary>One Verdict criterion's score and weight, copied into the log once the run is over.</summary>
public sealed record CriterionScore(string Id, double Score, double Weight);
