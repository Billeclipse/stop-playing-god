using Spg.Core.Model;

namespace Spg.Core.Events;

/// <summary>
/// Nobody answered a demand before its countdown ran out, so the town did <paramref name="OptionId"/> (the default) by
/// itself. Silence is a choice: the Verdict judges it like an answer. <paramref name="Judgment"/> must never be shown.
/// </summary>
public sealed record DemandTimedOut(long Tick, int DemandId, string Kind, string OptionId, DemandJudgment Judgment, string Outcome) : IDomainEvent;
