using Spg.Core.Model;

namespace Spg.Core.Events;

/// <summary>A riot broke out. If a clique started it: where, led by whom, and with whom; otherwise it began everywhere at once.</summary>
public sealed record RiotBroke(long Tick, int Deaths, TilePos? At = null, int? LeaderId = null, IReadOnlyList<int>? CliqueIds = null) : IDomainEvent;
