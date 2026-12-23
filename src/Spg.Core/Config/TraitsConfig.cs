namespace Spg.Core.Config;

/// <summary>Trait rolling and inheritance.</summary>
public sealed record TraitsConfig
{
    /// <summary>0 = children's traits are fully random, 1 = exact average of the parents.</summary>
    public required double InheritanceWeight { get; init; }

    public required double MutationSpread { get; init; }

    /// <summary>Share of the gap to their living parents' average that obedience, faith and greed close at adulthood.</summary>
    public required double UpbringingShare { get; init; }
}
