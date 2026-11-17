namespace Spg.Core.Config;

/// <summary>
/// Abstract town grid. Core only uses tiles; Godot decides pixel size. Fields are vertical bands on the left
/// and right edges, houses spiral outward from the centre.
/// </summary>
public sealed record LayoutConfig
{
    public required int Width { get; init; }

    public required int Height { get; init; }

    public required int FieldBandWidth { get; init; }

    public required int HouseSpacing { get; init; }

    /// <summary>Tiles kept free around the centre (stockpile, temple, plaza).</summary>
    public required int CentreRadius { get; init; }

    /// <summary>Random spread (in tiles) around a gathering point so crowds don't stack on one tile.</summary>
    public required int GatheringSpread { get; init; }
}
