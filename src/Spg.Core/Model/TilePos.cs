namespace Spg.Core.Model;

/// <summary>
/// An abstract grid position. Core has no pathfinding or pixels – only tiles – so the presentation layer
/// is free to animate movement between tiles however it likes.
/// </summary>
public readonly record struct TilePos(int X, int Y);
