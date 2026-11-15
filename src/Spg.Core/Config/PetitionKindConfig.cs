namespace Spg.Core.Config;

/// <summary>How often one kind of prayer is raised and how it reads on screen.</summary>
public sealed record PetitionKindConfig
{
    /// <summary>Relative chance of this kind among the kinds that have a petitioner.</summary>
    public required double Weight { get; init; }

    /// <summary>Card title template (<c>{name}</c>, <c>{law}</c>).</summary>
    public required string Title { get; init; }

    public required PetitionTextsConfig Need { get; init; }

    public required PetitionTextsConfig Whim { get; init; }
}
