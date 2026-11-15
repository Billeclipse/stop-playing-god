using Spg.Core.Model;

namespace Spg.Core.Events;

/// <summary>The god enabled or disabled a law (Decree). The Verdict judges consistency.</summary>
public sealed record LawChanged(long Tick, LawId Law, bool Enabled, double FaithLost, long Batch, bool Asked = false) : IDomainEvent;
