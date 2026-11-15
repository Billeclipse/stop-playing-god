namespace Spg.Core.Model;

/// <summary>What a prayer asks for. Each kind maps to work the town or the god already does, so granting adds no new power.</summary>
public enum PetitionKind
{
    /// <summary>A house, raised at once on the next free plot.</summary>
    House,

    /// <summary>A blessing on the petitioner's home.</summary>
    Food,

    /// <summary>The repeal of one active law.</summary>
    Repeal,
}
