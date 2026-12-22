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
    public static readonly Color LawBroken = new(1f, 0.15f, 0.1f);

    // Panels, cards and buttons take their colours from the pixel UI theme (godot/art/ui_theme.tres, D94).

    /// <summary>Body text on the theme's dark brown panels (the theme's own label colour, D94).</summary>
    public static readonly Color Text = new(0.95f, 0.92f, 0.85f);

    /// <summary>Quieter text (notes, labels before a value): warm grey, ≥ 5:1 on panels and cards (measured, D94).</summary>
    public static readonly Color TextDim = new(0.78f, 0.74f, 0.66f);
    public static readonly Color Warning = new(1f, 0.45f, 0.35f);
    public static readonly Color Good = new(0.5f, 0.9f, 0.55f);
    public static readonly Color Ambiguous = new(0.95f, 0.85f, 0.45f);

    /// <summary>Tie lines, their legend row and the board's ties column: friends, grudges, close family.</summary>
    public static readonly Color TieFriend = Good;
    public static readonly Color TieGrudge = new(1f, 0.3f, 0.25f);
    public static readonly Color TieFamily = new(1f, 0.8f, 0.25f);

    /// <summary>Dark edge under a tie line, so it reads on grass and roofs alike.</summary>
    public static readonly Color TieEdge = new(0.1f, 0.07f, 0.05f, 0.6f);

    /// <summary>Solid edge of the gold bar under a relative.</summary>
    public static readonly Color TieMarkEdge = new(0.1f, 0.07f, 0.05f);

    public static Color ForStage(Spg.Core.Model.LifeStage stage) => stage switch
    {
        Spg.Core.Model.LifeStage.Child => Child,
        Spg.Core.Model.LifeStage.Elder => Elder,
        _ => Adult,
    };
}
