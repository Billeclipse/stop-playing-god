using Godot;

namespace StopPlayingGod;

/// <summary>One "+N" badge: the people the crowd cap hides on a cluster of neighbouring capped tiles (world pixels).</summary>
public readonly record struct CrowdBadge(Vector2 At, int Count);
