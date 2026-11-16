using Godot;

namespace StopPlayingGod;

/// <summary>Placeholder art direction in one place: every colour the presentation uses.</summary>
public static class Palette
{
    public static readonly Color Ground = new(0.42f, 0.6f, 0.32f);
    public static readonly Color GridLine = new(1, 1, 1, 0.04f);
    public static readonly Color Field = new(0.36f, 0.33f, 0.16f);
    public static readonly Color Plaza = new(0.32f, 0.3f, 0.28f);
    public static readonly Color Temple = new(0.55f, 0.5f, 0.75f);
    public static readonly Color Stockpile = new(0.75f, 0.55f, 0.25f);
    public static readonly Color House = new(0.62f, 0.42f, 0.3f);
    public static readonly Color HouseCrowded = new(0.85f, 0.3f, 0.25f);
    public static readonly Color HouseOutline = new(0.1f, 0.07f, 0.05f);
    public static readonly Color Construction = new(0.9f, 0.85f, 0.6f, 0.8f);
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
