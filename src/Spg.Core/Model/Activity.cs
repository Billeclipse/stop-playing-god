namespace Spg.Core.Model;

/// <summary>
/// What a villager is doing this tick. Chosen by the utility AI, possibly overridden by law compliance,
/// and then carried out by the activity system. The presentation layer maps each one to a location/animation.
/// </summary>
public enum Activity
{
    Idle,
    Eat,
    Sleep,
    GatherFood,
    Build,
    Socialise,
    Reproduce,
    Worship,
    StealFood,

    /// <summary>Kneeling at the temple for someone who died (no worship: it changes neither faith nor mood).</summary>
    Mourn,
}
