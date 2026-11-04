using Godot;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// Presentation state of one villager: where they are drawn, where they are walking to, which way they face and
/// what they are doing. Purely visual – Core decides the target tile, this only animates getting there.
/// </summary>
public sealed class Walker
{
    public int Id { get; init; }

    public Vector2 Position { get; set; }

    public Vector2 Target { get; set; }

    public float Facing { get; set; } = 1;

    public float WalkPhase { get; set; }

    public bool Moving { get; set; }

    public Activity Activity { get; set; }

    public LifeStage Stage { get; set; }

    public Sex Sex { get; set; }

    /// <summary>Seconds left on the red law-broken flash / icon.</summary>
    public float LawFlash { get; set; }

    /// <summary>Inside their house (asleep / at home with their partner) – not drawn.</summary>
    public bool Indoors { get; set; }
}
