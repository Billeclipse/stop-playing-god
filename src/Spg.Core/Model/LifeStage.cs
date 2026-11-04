namespace Spg.Core.Model;

/// <summary>
/// Coarse age group. Cached on the villager (by the aging system) so other systems can branch on it
/// without re-deriving ages from config every time.
/// </summary>
public enum LifeStage
{
    Child,
    Adult,
    Elder,
}
