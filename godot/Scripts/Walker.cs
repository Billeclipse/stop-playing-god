using Godot;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// Presentation state of one villager: where they are drawn, where they are walking to, which way they face, what they
/// are doing, their look (palette slots) and whether the crowd cap hides them. Purely visual – Core decides where they
/// want to be, <see cref="Gait"/> how they get there.
/// </summary>
public sealed class Walker
{
    public int Id { get; init; }

    public Vector2 Position { get; set; }

    /// <summary>Where the trip they are on ends (or where they stand).</summary>
    public Vector2 Target { get; set; }

    /// <summary>Where Core has them now; the next trip goes there.</summary>
    public Vector2 Wanted { get; set; }

    public Activity WantedActivity { get; set; }

    /// <summary>Tiles per second right now, before the game speed (easing in and out).</summary>
    public float Speed { get; set; }

    /// <summary>Game hours they still stay where they are.</summary>
    public float Stay { get; set; }

    /// <summary>Trips so far: each stay is a little different.</summary>
    public int Trips { get; set; }

    /// <summary>An open card is about them: they keep up with Core instead of skipping trips.</summary>
    public bool IsSubject { get; set; }

    /// <summary>Something happens to them at <see cref="Target"/> (a theft, a fight): they hurry there and stay for it.</summary>
    public bool Called { get; set; }

    /// <summary>What shows once they are there.</summary>
    public Action? WhenThere { get; set; }

    /// <summary>The strangers card a visitor waits for; null for villagers and raiders.</summary>
    public int? Card { get; init; }

    /// <summary>A visitor on the way back into the forest.</summary>
    public bool Leaving { get; set; }

    /// <summary>Game hours they are drawn even if indoors: an answer about them is being shown.</summary>
    public float Spotlight { get; set; }


    /// <summary>The tile their feet are on this frame (what the crowd cap counts by).</summary>
    public Vector2I Spot { get; set; }

    public float Facing { get; set; } = 1;

    public float WalkPhase { get; set; }

    public bool Moving { get; set; }

    /// <summary>What they are seen doing: what Core had them do when this trip began.</summary>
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
