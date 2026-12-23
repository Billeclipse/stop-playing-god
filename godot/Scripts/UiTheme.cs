using Godot;

namespace StopPlayingGod;

/// <summary>
/// The one UI theme (D94): <c>res://art/ui_theme.tres</c>, built from Kenney's Pixel UI pack and merged into the
/// project's custom theme (<c>gui/theme/custom</c>, an empty theme Godot can load before the first import) by
/// <see cref="Apply"/> before Main builds its UI (D97), so every Control – in every CanvasLayer, tooltips included – gets
/// it without a per-widget override. All its style boxes live in the resource; code only looks them up (never builds one). Prose
/// keeps today's font with lowercase; KenPixel (capitals only) is the <c>PixelLabel</c> / <c>HeaderLabel</c> variations
/// for numbers and short titles. This class names the theme's type variations and does the two things a resource
/// cannot: nearest filtering for the UI's pixel art, and a fallback for the glyphs KenPixel lacks.
/// </summary>
public static class UiTheme
{
    public const string ThemePath = "res://art/ui_theme.tres";

    /// <summary>The project theme setting's resource: empty, so Godot can load it before the first import (D97).</summary>
    public const string ProjectThemePath = "res://art/project_theme.tres";

    /// <summary>Label variation in KenPixel 16 (2 × its 8 px grid): numbers and short titles.</summary>
    public const string Pixel = "PixelLabel";

    /// <summary>Label variation in KenPixel 16, gold: section headers.</summary>
    public const string Header = "HeaderLabel";

    public const string TopBar = "TopBar";
    public const string VerdictPanel = "VerdictPanel";
    public const string CardPanel = "CardPanel";
    public const string CardEmpty = "CardEmpty";
    public const string InsetPanel = "InsetPanel";
    public const string DangerButton = "DangerButton";

    /// <summary>A button with narrow sides: three options and Find share a demand card's 321 px.</summary>
    public const string CardButton = "CardButton";

    public const string SelectedButton = "SelectedButton";
    public const string PowerBar = "PowerBar";
    public const string ChaosBar = "ChaosBar";

    /// <summary>Theme type of the board's row backgrounds (styles normal / hover / selected).</summary>
    public const string BoardRow = "BoardRow";

    /// <summary>Theme type of the fold-out arrows (icons open / closed / close_left).</summary>
    public const string Fold = "Fold";

    /// <summary>
    /// The pixel theme resource itself (cached by Godot), so a lookup never depends on whether <see cref="Install"/> has
    /// run yet; the project theme holds the same style boxes, fonts and icons once it has.
    /// </summary>
    public static Theme Current => GD.Load<Theme>(ThemePath);

    /// <summary>True once the pixel theme has been merged into the project theme.</summary>
    public static bool Installed => ThemeDB.GetProjectTheme() is { } project && project.HasStylebox("panel", "TooltipPanel");

    /// <summary>
    /// Merges the pixel theme into the (empty) project theme. <see cref="Theme.MergeWith"/> copies every item and type
    /// variation but not the theme-wide defaults, so those are copied too. Idempotent.
    /// </summary>
    public static void Install()
    {
        if (ThemeDB.GetProjectTheme() is not { } project)
        {
            throw new System.InvalidOperationException($"gui/theme/custom must name {ProjectThemePath} (D97)");
        }

        if (Installed)
        {
            return;
        }

        var pixel = GD.Load<Theme>(ThemePath);
        project.MergeWith(pixel);
        project.DefaultFontSize = pixel.DefaultFontSize;
        project.DefaultBaseScale = pixel.DefaultBaseScale;
        project.DefaultFont = pixel.DefaultFont;
    }

    /// <summary>KenPixel, as the theme holds it.</summary>
    public static Font PixelFont => Current.GetFont("font", Pixel);

    /// <summary>The prose font (today's default font).</summary>
    public static Font ProseFont => ThemeDB.FallbackFont;

    /// <summary>A style box of the theme (looked up, never created).</summary>
    public static StyleBox Box(string name, string type) => Current.GetStylebox(name, type);

    public static Texture2D Icon(string name, string type) => Current.GetIcon(name, type);

    /// <summary>
    /// Installs the theme (<see cref="Install"/>), then: nearest filtering for the main window's canvas items, so the 2× pixel-art boxes stay crisp at 1920×1080 (3 screen
    /// pixels per art pixel); and today's font as KenPixel's fallback for the few glyphs it lacks (–, ½, ●).
    /// </summary>
    public static void Apply(Window root)
    {
        Install();
        root.CanvasItemDefaultTextureFilter = Viewport.DefaultCanvasItemTextureFilter.Nearest;
        var pixel = PixelFont;
        if (pixel.Fallbacks.Count == 0)
        {
            pixel.Fallbacks = new Godot.Collections.Array<Font> { ThemeDB.FallbackFont };
        }
    }
}
