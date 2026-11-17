namespace Spg.Core.Events;

/// <summary>
/// Marker for everything the simulation announces. Godot listens to these for visuals and sounds;
/// Core systems and the judgment log can listen too. Events are facts about the past – never commands.
/// </summary>
public interface IDomainEvent
{
    /// <summary>Tick during which the event happened.</summary>
    long Tick { get; }
}
