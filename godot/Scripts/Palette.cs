using Godot;

namespace StopPlayingGod;

/// <summary>Every colour the presentation draws with in code (UI, people, marks); world art comes from SpriteCatalog (D91).</summary>
public static class Palette
{
    public static readonly Color HouseOutline = new(0.1f, 0.07f, 0.05f);
    public static readonly Color FreePlot = new(1f, 0.95f, 0.8f, 0.18f);

    public static readonly Color Child = new(0.55f, 0.82f, 1f);
    public static readonly Color Adult = new(0.98f, 0.82f, 0.4f);
    public static readonly Color Elder = new(0.82f, 0.82f, 0.86f);
    public static readonly Color Selection = new(1, 1, 1);
    public static readonly Color LawBroken = new(1f, 0.15f, 0.1f);

    public static readonly Color Panel = new(0.07f, 0.08f, 0.1f, 0.92f);

    /// <summary>A prayer card lies over the town and lets clicks through, so what is under it stays visible.</summary>
    public static readonly Color PrayerCard = new(0.07f, 0.08f, 0.1f, 0.8f);
    public static readonly Color TextDim = new(0.7f, 0.72f, 0.76f);
    public static readonly Color Warning = new(1f, 0.45f, 0.35f);
    public static readonly Color Good = new(0.5f, 0.9f, 0.55f);
    public static readonly Color Ambiguous = new(0.95f, 0.85f, 0.45f);

    public static Color ForStage(Spg.Core.Model.LifeStage stage) => stage switch
    {
        Spg.Core.Model.LifeStage.Child => Child,
        Spg.Core.Model.LifeStage.Elder => Elder,
        _ => Adult,
    };
}
