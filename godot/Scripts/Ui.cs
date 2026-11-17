using Godot;

namespace StopPlayingGod;

/// <summary>Tiny helpers for building placeholder UI in code (no theme assets needed).</summary>
public static class Ui
{
    public static StyleBoxFlat PanelStyle(Color? colour = null, int margin = 8)
    {
        var sb = new StyleBoxFlat { BgColor = colour ?? Palette.Panel };
        sb.SetCornerRadiusAll(4);
        sb.SetContentMarginAll(margin);
        return sb;
    }

    public static PanelContainer Panel(Color? colour = null, int margin = 8)
    {
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", PanelStyle(colour, margin));
        return panel;
    }

    public static Label Label(string text = "", int size = 14, Color? colour = null)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", size);
        if (colour is { } c)
        {
            label.AddThemeColorOverride("font_color", c);
        }

        return label;
    }

    public static Label Heading(string text) => Label(text.ToUpperInvariant(), 12, Palette.TextDim);

    public static Button Button(string text, Action onPressed, string tooltip = "")
    {
        var button = new Button { Text = text, TooltipText = tooltip, FocusMode = Control.FocusModeEnum.None };
        button.Pressed += onPressed;
        return button;
    }

    /// <summary>
    /// Gives a button a face that stands out from the panel under it – for panels where the buttons are the only
    /// parts that take the mouse, so it must be plain where they begin and end. Builds its style boxes once.
    /// </summary>
    public static void Face(Button button)
    {
        button.AddThemeStyleboxOverride("normal", ButtonFace(0.14f));
        button.AddThemeStyleboxOverride("hover", ButtonFace(0.26f));
        button.AddThemeStyleboxOverride("pressed", ButtonFace(0.36f));
        button.AddThemeStyleboxOverride("disabled", ButtonFace(0.05f));
    }

    private static StyleBoxFlat ButtonFace(float alpha)
    {
        var sb = new StyleBoxFlat { BgColor = new Color(1, 1, 1, alpha), ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 3, ContentMarginBottom = 3 };
        sb.SetCornerRadiusAll(3);
        return sb;
    }

    public static ProgressBar Bar(Color fill, double max = 100) => BarWithFill(fill, max).Bar;

    /// <summary>A bar plus its fill style box; keep the style box to recolour the bar without allocating.</summary>
    public static (ProgressBar Bar, StyleBoxFlat Fill) BarWithFill(Color fill, double max = 100)
    {
        var bar = new ProgressBar { MinValue = 0, MaxValue = max, ShowPercentage = false, CustomMinimumSize = new Vector2(80, 14) };
        var fillStyle = PanelStyle(fill, 0);
        bar.AddThemeStyleboxOverride("fill", fillStyle);
        bar.AddThemeStyleboxOverride("background", PanelStyle(new Color(0, 0, 0, 0.5f), 0));
        return (bar, fillStyle);
    }
}
