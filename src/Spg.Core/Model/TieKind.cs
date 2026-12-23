namespace Spg.Core.Model;

/// <summary>What one villager is to another beyond blood. Family is not a tie: it stays as the ids on the villager.</summary>
public enum TieKind
{
    Friend,

    /// <summary>One-sided: the other may not even know.</summary>
    Grudge,
}
