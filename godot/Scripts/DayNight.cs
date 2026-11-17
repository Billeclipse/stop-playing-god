using Godot;

namespace StopPlayingGod;

/// <summary>Tints the world (not the HUD) by the hour: warm mornings, bright days, golden evenings, blue nights.</summary>
public sealed partial class DayNight : CanvasModulate
{
    private static readonly Color Night = new(0.42f, 0.48f, 0.72f);
    private static readonly Color Dawn = new(0.95f, 0.8f, 0.75f);
    private static readonly Color Day = new(1f, 1f, 1f);
    private static readonly Color Dusk = new(1f, 0.82f, 0.62f);

    /// <summary>Sets the tint for a fractional hour of the day (0–24).</summary>
    public void SetHour(double hour)
    {
        var h = (float)(hour % 24);
        var colour = h switch
        {
            < 5 => Night,
            < 7 => Night.Lerp(Dawn, (h - 5) / 2),
            < 9 => Dawn.Lerp(Day, (h - 7) / 2),
            < 17 => Day,
            < 19.5f => Day.Lerp(Dusk, (h - 17) / 2.5f),
            < 22 => Dusk.Lerp(Night, (h - 19.5f) / 2.5f),
            _ => Night,
        };

        if (!colour.IsEqualApprox(Color))
        {
            Color = colour;
        }
    }
}
