using Godot;

namespace StopPlayingGod;

/// <summary>A house's resident count for <see cref="MapBadges"/>: where it goes (world pixels), how many live there, for how many.</summary>
public readonly record struct HouseBadge(Vector2 At, int Residents, int Capacity);
