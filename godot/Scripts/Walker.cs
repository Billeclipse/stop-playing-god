using Godot;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// Presentation state of one villager: where they are drawn, where they are walking to, which way they face, what they
/// are doing, their look (palette slots) and whether the crowd cap hides them. Purely visual – Core decides the target
/// tile, this only animates getting there.
/// </summary>
public sealed class Walker
{
    public int Id { get; init; }

    public Vector2 Position { get; set; }

    public Vector2 Target { get; set; }

    /// <summary>The tile their feet are on this frame (what the crowd cap counts by).</summary>
    public Vector2I Spot { get; set; }

    public float Facing { get; set; } = 1;

    public float WalkPhase { get; set; }

    public bool Moving { get; set; }

    public Activity Activity { get; set; }

    /// <summary>Their house in Core (who mourns with whom, D93).</summary>
    public int? HomeId { get; set; }

    public LifeStage Stage { get; set; }

    public Sex Sex { get; set; }

    /// <summary>Hair and clothes palette slots (from the id hash, fixed for life).</summary>
    public int Hair { get; init; }

    public int Clothes { get; init; }

    /// <summary>Game hours left on the red law-broken outline flash.</summary>
    public float LawFlash { get; set; }

    /// <summary>Game hours left of riot jitter (and anger, and maybe a torch).</summary>
    public float Riot { get; set; }

    /// <summary>Inside their house (asleep / at home with their partner) – not drawn.</summary>
    public bool Indoors { get; set; }

    /// <summary>Arrived on a tile that already shows the crowd cap's worth of people – counted in a "+N" badge instead.</summary>
    public bool Hidden { get; set; }
}
