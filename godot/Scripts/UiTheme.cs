using Godot;

namespace StopPlayingGod;

/// <summary>
/// The one UI theme (D94): <c>res://art/ui_theme.tres</c>, built from Kenney's Pixel UI pack and set as the project's
/// custom theme (<c>gui/theme/custom</c>), so every Control – in every CanvasLayer, tooltips included – gets it without a
/// per-widget override. All its style boxes live in the resource; code only looks them up (never builds one). Prose
/// keeps today's font with lowercase; KenPixel (capitals only) is the <c>PixelLabel</c> / <c>HeaderLabel</c> variations
/// for numbers and short titles. This class names the theme's type variations and does the two things a resource
/// cannot: nearest filtering for the UI's pixel art, and a fallback for the glyphs KenPixel lacks.
/// </summary>
public static class UiTheme
{
    public const string ThemePath = "res://art/ui_theme.tres";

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
    public const string SelectedButton = "SelectedButton";
    public const string PowerBar = "PowerBar";
    public const string ChaosBar = "ChaosBar";

    /// <summary>Theme type of the board's row backgrounds (styles normal / hover / selected).</summary>
    public const string BoardRow = "BoardRow";

    /// <summary>Theme type of the fold-out arrows (icons open / closed / close_left).</summary>
    public const string Fold = "Fold";

    /// <summary>The project theme (the resource above).</summary>
    public static Theme Current => ThemeDB.GetProjectTheme() ?? GD.Load<Theme>(ThemePath);

    /// <summary>KenPixel, as the theme holds it.</summary>
    public static Font PixelFont => Current.GetFont("font", Pixel);

    /// <summary>The prose font (today's default font).</summary>
    public static Font ProseFont => ThemeDB.FallbackFont;

    /// <summary>A style box of the theme (looked up, never created).</summary>
    public static StyleBox Box(string name, string type) => Current.GetStylebox(name, type);

    public static Texture2D Icon(string name, string type) => Current.GetIcon(name, type);

    /// <summary>
    /// Nearest filtering for the main window's canvas items, so the 2× pixel-art boxes stay crisp at 1920×1080 (3 screen
    /// pixels per art pixel); and today's font as KenPixel's fallback for the few glyphs it lacks (–, ½, ●).
    /// </summary>
    public static void Apply(Window root)
    {
        root.CanvasItemDefaultTextureFilter = Viewport.DefaultCanvasItemTextureFilter.Nearest;
        var pixel = PixelFont;
        if (pixel.Fallbacks.Count == 0)
        {
            pixel.Fallbacks = new Godot.Collections.Array<Font> { ThemeDB.FallbackFont };
        }
    }
}
