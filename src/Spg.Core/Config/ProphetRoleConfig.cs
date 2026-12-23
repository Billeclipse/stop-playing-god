namespace Spg.Core.Config;

/// <summary>Who can be the town's one prophet (docs/design-v0.3.md §B5 #10, D122).</summary>
public sealed record ProphetRoleConfig
{
    public required double MinFaith { get; init; }

    public required int MinFriends { get; init; }
}
