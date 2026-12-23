namespace StopPlayingGod;

/// <summary>
/// One balloon in the emote pool (D93): over a villager or over a house (zZz), from one game hour to another. A plain
/// struct in a fixed array – triggering and drawing allocate nothing.
/// </summary>
public struct Emote
{
    public EmoteKind Kind;

    /// <summary>A villager id, or a house id when <see cref="OnHouse"/>.</summary>
    public int Target;

    public bool OnHouse;

    /// <summary>The villager the balloon travels from on its way to <see cref="Target"/>; null for one that stays put.</summary>
    public int? From;

    public int Priority;

    public double Start;

    public double End;

    /// <summary>False = a free slot.</summary>
    public bool Live;
}
