using Godot;

namespace StopPlayingGod.Tests.Spike;

/// <summary>
/// One tile of a multi-tile picture (a house is roof + walls). <paramref name="Roof"/> marks the pieces that take the
/// per-house roof tint, so variety comes from tint rather than from more sprites (design-v0.3 §A4).
/// </summary>
public sealed record SpikePiece(Vector2 Offset, SpikeSprite Sprite, bool Roof = false);
