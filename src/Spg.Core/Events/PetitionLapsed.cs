using Spg.Core.Model;

namespace Spg.Core.Events;

/// <summary>
/// A prayer went unanswered until it lapsed. <paramref name="Outcome"/> is the town's reaction for the event feed;
/// <paramref name="Deserved"/> is for the Verdict only and must not be shown.
/// </summary>
public sealed record PetitionLapsed(long Tick, int PetitionId, PetitionKind Kind, int VillagerId, bool Deserved, string Outcome) : IDomainEvent;
