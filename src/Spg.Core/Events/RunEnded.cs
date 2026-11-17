using Spg.Core.Model;

namespace Spg.Core.Events;

/// <summary>The run is over (Reset or extinction). Fired exactly once per run; the Verdict follows.</summary>
public sealed record RunEnded(long Tick, RunEndReason Reason) : IDomainEvent;
