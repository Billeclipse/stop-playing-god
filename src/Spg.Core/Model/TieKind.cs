namespace Spg.Core.Model;

/// <summary>What one villager is to another beyond blood. Family is not a tie: it stays as the ids on the villager.</summary>
public enum TieKind
{
    Friend,

    /// <summary>Modelled and capped since I1; the systems that create grudges come with I2.</summary>
    Grudge,
}
