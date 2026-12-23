using Spg.Core.Model;

namespace Spg.Core.Events;

/// <summary>Witnesses told their friends, and it moved at least one of them (<paramref name="Told"/>).</summary>
public sealed record TaleSpread(long Tick, TaleKind Kind, int SubjectId, string SubjectName, IReadOnlyList<Telling> Told) : IDomainEvent;
