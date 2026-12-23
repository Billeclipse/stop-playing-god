using Spg.Core.Model;

namespace Spg.Core.Events;

/// <summary>People saw a theft, a violent death or a ruling. <paramref name="WitnessIds"/> is in id order.</summary>
public sealed record ActWitnessed(long Tick, int SubjectId, IReadOnlyList<int> WitnessIds) : IDomainEvent;
