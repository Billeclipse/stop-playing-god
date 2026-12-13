using Godot;

namespace StopPlayingGod;

/// <summary>
/// Keeps the game window at least as big as the layout's design size – the project's viewport size, 1280×720 – so
/// the UI is never downscaled. Below it, the "canvas_items" stretch drops pixels from prose ("Worsh p", QA B11, D104).
/// On a screen whose usable area is smaller than that, the minimum is the usable area, so the window still fits.
/// </summary>
public static class WindowLimits
{
    /// <summary>The design size from the project settings (no separate tunable: the layout is built for it).</summary>
    public static Vector2I DesignSize => new(
        (int)ProjectSettings.GetSetting("display/window/size/viewport_width"),
        (int)ProjectSettings.GetSetting("display/window/size/viewport_height"));

    public static void Apply(Window window)
    {
        var minimum = DesignSize;
        var usable = DisplayServer.ScreenGetUsableRect(window.CurrentScreen).Size;
        if (usable.X > 0 && usable.Y > 0) // headless reports no screen
        {
            minimum = new Vector2I(Mathf.Min(minimum.X, usable.X), Mathf.Min(minimum.Y, usable.Y));
        }

        window.MinSize = minimum;
    }
}
