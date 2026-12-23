namespace Spg.Core.Model;

/// <summary>
/// Why a tie exists – the fact the god can check in the inspector. Friendships remember where the two were together when
/// it formed; grudges remember what was done (docs/design-v0.3.md §B5 #4).
/// </summary>
public enum TieCause
{
    Fields,
    Plaza,
    Temple,
    Home,
    WitnessedTheft,

    /// <summary>A friend who saw it told them.</summary>
    HeardOfTheft,

    Fight,

    /// <summary>The other brought them to trial, and the town punished them.</summary>
    Accusation,
}
