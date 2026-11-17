namespace Spg.Core.Events;

/// <summary>A consequence came back (a pardoned culprit broke the law again, raiders came). <paramref name="Text"/> is for the feed.</summary>
public sealed record EchoFired(long Tick, string Kind, int? VillagerId, string Text) : IDomainEvent;
