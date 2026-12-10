using Godot;

namespace StopPlayingGod;

/// <summary>
/// Tiny helpers for building the UI in code. Every look comes from the project theme (<see cref="UiTheme"/>, D94):
/// these only pick a theme type variation, a size or a text colour – they never make a style box.
/// </summary>
public static class Ui
{
    /// <summary>Prose size at the base 1280×720 canvas (D94: at least ~14 px on screen at 720p).</summary>
    public const int ProseSize = 14;

    /// <summary>A panel in the theme's look (<paramref name="variation"/> picks e.g. a card or the top bar).</summary>
    public static PanelContainer Panel(string variation = "")
    {
        var panel = new PanelContainer { ThemeTypeVariation = variation };
        return panel;
    }

    /// <summary>A prose label in today's font (lowercase kept).</summary>
    public static Label Label(string text = "", int size = ProseSize, Color? colour = null)
    {
        var label = new Label { Text = text };
        if (size != ProseSize)
        {
            label.AddThemeFontSizeOverride("font_size", size);
        }

        if (colour is { } c)
        {
            label.AddThemeColorOverride("font_color", c);
        }

        return label;
    }

    /// <summary>A number or short title in KenPixel (capitals only, so keep it short).</summary>
    public static Label Pixel(string text = "", Color? colour = null)
    {
        var label = new Label { Text = text, ThemeTypeVariation = UiTheme.Pixel };
        if (colour is { } c)
        {
            label.AddThemeColorOverride("font_color", c);
        }

        return label;
    }

    /// <summary>A section header in KenPixel; <paramref name="note"/>, if any, follows in small prose.</summary>
    public static Control Heading(string text, string note = "")
    {
        var title = new Label { Text = text.ToUpperInvariant(), ThemeTypeVariation = UiTheme.Header };
        if (note.Length == 0)
        {
            return title;
        }

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        row.AddChild(title);
        var small = Label(note, ProseSize, Palette.TextDim);
        small.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(small);
        return row;
    }

    public static Button Button(string text, Action onPressed, string tooltip = "")
    {
        var button = new Button { Text = text, TooltipText = tooltip, FocusMode = Control.FocusModeEnum.None };
        button.Pressed += onPressed;
        return button;
    }

    /// <summary>A Pixel UI bar; <paramref name="variation"/> picks its fill (<see cref="UiTheme.PowerBar"/>, <see cref="UiTheme.ChaosBar"/>).</summary>
    public static ProgressBar Bar(string variation = "", double max = 100) =>
        new() { MinValue = 0, MaxValue = max, ShowPercentage = false, CustomMinimumSize = new Vector2(80, 14), ThemeTypeVariation = variation };
}
