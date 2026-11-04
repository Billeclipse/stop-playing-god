using Spg.Core.Model;

namespace Spg.Core.Events;

/// <summary>The god smote someone. Records whether they were a rule-breaker – the Verdict cares.</summary>
public sealed record VillagerSmitten(long Tick, int VillagerId, string Name, int LawsBroken, LawId? LastLawBroken, IReadOnlyList<LawId> LawsBrokenKinds, bool BrokeLawRecently) : IDomainEvent;
