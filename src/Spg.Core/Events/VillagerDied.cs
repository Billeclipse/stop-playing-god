using Spg.Core.Model;

namespace Spg.Core.Events;

/// <summary>Someone died. The cause matters to the Verdict (smiting vs. old age).</summary>
public sealed record VillagerDied(long Tick, int VillagerId, string Name, double AgeYears, DeathCause Cause) : IDomainEvent;
