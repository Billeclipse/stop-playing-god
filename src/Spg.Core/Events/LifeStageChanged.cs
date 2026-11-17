using Spg.Core.Model;

namespace Spg.Core.Events;

/// <summary>A villager grew up or grew old; the presentation recolours them.</summary>
public sealed record LifeStageChanged(long Tick, int VillagerId, LifeStage Stage) : IDomainEvent;
