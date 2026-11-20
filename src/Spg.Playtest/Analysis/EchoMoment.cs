namespace Spg.Playtest.Analysis;

/// <summary>A consequence the player saw in the feed, and when.</summary>
public sealed record EchoMoment(double Wall, string Kind, string Text);
