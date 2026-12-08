using Godot;

namespace StopPlayingGod;

/// <summary>
/// The numbers on the map – every occupied house's resident count and the crowd cap's "+N" per cluster – as crisp text
/// in one badge style (D92). Lives in a <c>CanvasLayer</c> inside the map viewport, so it draws in that viewport's
/// physical pixels (never scaled with the camera, never tinted by the night) at a fixed on-screen size: about 10 px
/// digits at every zoom and window size. House counts are white up to capacity, amber over it, red at 1.5× or more.
/// </summary>
public sealed partial class MapBadges : Node2D
{
    /// <summary>Font size in logical pixels (digits ≈ 10 px tall on screen).</summary>
    public const int FontSize = 14;

    private static readonly Color Background = new(0.08f, 0.08f, 0.1f, 0.82f);
    private static readonly Color Border = new(0, 0, 0, 0.9f);
    private static readonly Color Full = Colors.White;
    private static readonly Color Over = new(1f, 0.72f, 0.2f);
    private static readonly Color FarOver = new(1f, 0.32f, 0.26f);

    private readonly string[] _numbers = new string[1000];
    private readonly string[] _plus = new string[2000];
    private BuildingsLayer? _buildings;
    private Crowds? _crowds;

    /// <summary>Physical pixels per logical pixel of the map (1 at 1280×720, 1.5 at 1920×1080).</summary>
    public float PixelScale { get; set; } = 1;

    /// <summary>How many badges the last frame drew (the SmokeTest counts them).</summary>
    public int HouseBadgeCount { get; private set; }

    public int CrowdBadgeCount { get; private set; }

    /// <summary>The on-screen font size used last frame, in physical pixels.</summary>
    public int PhysicalFontSize { get; private set; }

    public void Bind(BuildingsLayer buildings, Crowds crowds)
    {
        _buildings = buildings;
        _crowds = crowds;
    }

    /// <summary>Colour of a house count: white ≤ capacity, amber over it, red at 1.5× or more.</summary>
    public static Color HouseColour(int residents, int capacity) =>
        residents <= capacity ? Full : residents >= capacity * 1.5f ? FarOver : Over;

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        HouseBadgeCount = 0;
        CrowdBadgeCount = 0;
        if (_buildings is null || _crowds is null)
        {
            return;
        }

        var font = ThemeDB.FallbackFont;
        var size = Mathf.RoundToInt(FontSize * PixelScale);
        PhysicalFontSize = size;
        var toScreen = GetViewport().CanvasTransform;
        foreach (var badge in _buildings.HouseBadges)
        {
            Badge(font, size, toScreen * badge.At, Number(badge.Residents), HouseColour(badge.Residents, badge.Capacity));
            HouseBadgeCount++;
        }

        foreach (var badge in _crowds.Badges)
        {
            Badge(font, size, toScreen * badge.At, Plus(badge.Count), Full);
            CrowdBadgeCount++;
        }
    }

    private void Badge(Font font, int size, Vector2 centre, string text, Color colour)
    {
        var textSize = font.GetStringSize(text, HorizontalAlignment.Left, -1, size);
        var pad = new Vector2(Mathf.Round(size * 0.3f), Mathf.Round(size * 0.05f));
        var rect = new Rect2((centre - ((textSize + (2 * pad)) / 2)).Round(), (textSize + (2 * pad)).Round());
        DrawRect(rect.Grow(1), Border);
        DrawRect(rect, Background);
        DrawString(font, new Vector2(rect.Position.X + pad.X, rect.Position.Y + pad.Y + font.GetAscent(size)), text, HorizontalAlignment.Left, -1, size, colour);
    }

    /// <summary>Cached number strings (no per-frame string allocation).</summary>
    private string Number(int n) =>
        n is >= 0 and < 1000 ? _numbers[n] ??= n.ToString(System.Globalization.CultureInfo.InvariantCulture) : n.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private string Plus(int n) =>
        n is >= 0 and < 2000 ? _plus[n] ??= $"+{n}" : $"+{n}";
}
