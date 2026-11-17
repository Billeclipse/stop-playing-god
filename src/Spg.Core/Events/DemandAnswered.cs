using Spg.Core.Model;

namespace Spg.Core.Events;

/// <summary>
/// The god answered a demand with <paramref name="OptionId"/>; <paramref name="Outcome"/> is the town's reaction for the
/// feed. <paramref name="Judgment"/> is for the Verdict only and must never be shown.
/// </summary>
public sealed record DemandAnswered(long Tick, int DemandId, string Kind, string OptionId, DemandJudgment Judgment, string Outcome) : IDomainEvent;
