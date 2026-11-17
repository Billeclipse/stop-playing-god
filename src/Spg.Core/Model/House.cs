namespace Spg.Core.Model;

/// <summary>
/// A finished home on the grid. Capacity is soft: more people can live in it, which is exactly what makes a
/// town feel crowded (and raises chaos).
/// </summary>
public sealed class House
{
    public int Id { get; set; }

    public TilePos Tile { get; set; }

    public int Capacity { get; set; }

    public long BuiltAtTick { get; set; }
}
