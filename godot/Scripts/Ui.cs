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

    public static ProgressBar Bar(Color fill, double max = 100) => BarWithFill(fill, max).Bar;

    /// <summary>A bar plus its fill style box; keep the style box to recolour the bar without allocating.</summary>
    public static (ProgressBar Bar, StyleBoxFlat Fill) BarWithFill(Color fill, double max = 100)
    {
        var bar = new ProgressBar { MinValue = 0, MaxValue = max, ShowPercentage = false, CustomMinimumSize = new Vector2(110, 14) };
        var fillStyle = PanelStyle(fill, 0);
        bar.AddThemeStyleboxOverride("fill", fillStyle);
        bar.AddThemeStyleboxOverride("background", PanelStyle(new Color(0, 0, 0, 0.5f), 0));
        return (bar, fillStyle);
    }
}
