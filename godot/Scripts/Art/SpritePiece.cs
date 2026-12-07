using Godot;

namespace StopPlayingGod;

/// <summary>
/// One source rectangle of a sheet placed at an offset inside a <see cref="SpriteSet"/> (source pixels). A plain value,
/// so drawing a set allocates nothing.
/// </summary>
public readonly record struct SpritePiece(Texture2D Texture, Rect2 Region, Vector2 Offset);
