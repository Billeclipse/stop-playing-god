using Spg.Core.Model;

namespace Spg.Core.Events;

/// <summary>A villager began to pray for something; the presentation shows a card until it is answered or lapses.</summary>
public sealed record PetitionRaised(long Tick, int PetitionId, PetitionKind Kind, int VillagerId, string Title, string Speech) : IDomainEvent;
