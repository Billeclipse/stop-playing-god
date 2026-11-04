namespace Spg.Core.Events;

/// <summary>A lost town calmed down below the recovery level; suffering stops counting and the HUD clears "TOWN LOST".</summary>
public sealed record TownRecovered(long Tick) : IDomainEvent;
