namespace Spg.Core.Events;

/// <summary>Someone devout shared a meal with a hungry friend or housemate – who, perhaps, was on the way to steal one.</summary>
public sealed record MealGiven(long Tick, int GiverId, int ReceiverId, bool PreventedTheft) : IDomainEvent;
