namespace Spg.Core.Events;

/// <summary>Yesterday a new grudge crossed older ones between two families, enough to make a feud. The names are the families'.</summary>
public sealed record FeudBegan(long Tick, int AId, int BId, string AName, string BName) : IDomainEvent;
