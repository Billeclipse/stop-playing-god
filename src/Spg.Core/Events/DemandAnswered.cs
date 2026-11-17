using Spg.Core.Model;

namespace Spg.Core.Events;

/// <summary>
/// The god answered a demand with <paramref name="OptionId"/>. <paramref name="Judgment"/> is for the Verdict only and
/// must never be shown.
/// </summary>
public sealed record DemandAnswered(long Tick, int DemandId, string Kind, string OptionId, DemandJudgment Judgment) : IDomainEvent;
