using Godot;

namespace StopPlayingGod;

/// <summary>
/// One building sprite placed in the world (top-left in world pixels), drawn by <see cref="BaseY"/> – the y where it
/// meets the ground, which is also how it sorts against people and trees – then in the order placed.
/// </summary>
public readonly record struct PlacedSprite(float BaseY, int Order, SpriteSet Sprite, Vector2 TopLeft, Color Modulate);
