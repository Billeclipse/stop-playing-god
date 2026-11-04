namespace Spg.Core.Config;

/// <summary>Name pools for generated villagers (loaded from names.json).</summary>
public sealed record NamesConfig
{
    public required IReadOnlyList<string> Female { get; init; }

    public required IReadOnlyList<string> Male { get; init; }

    public required IReadOnlyList<string> Family { get; init; }
}
