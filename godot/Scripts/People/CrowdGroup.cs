namespace StopPlayingGod;

/// <summary>The walkers whose feet are on one tile, in id order, and how many of them the crowd cap hid this frame.</summary>
public sealed class CrowdGroup
{
    public List<Walker> Members { get; } = new();

    /// <summary>Visible people on the tile this frame (drawn or hidden).</summary>
    public int Arrived { get; set; }

    /// <summary>Of those, hidden by the cap.</summary>
    public int Hidden { get; set; }
}
