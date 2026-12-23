using Godot;

namespace StopPlayingGod;

/// <summary>
/// The player's view of the valley (D90, D91). The map viewport renders at physical pixels, so <see cref="Camera2D.Zoom"/>
/// is physical pixels per world unit, and the art zoom (screen pixels per source art pixel) is
/// <c>Zoom × world units per art pixel</c>. Default view: the largest integer art zoom of at least 2× that shows the
/// whole valley, else the zoom that fits it (fit ×1.52 at 1280×720, a crisp 2× at 1920×1080); it follows window
/// resizes until the player steers. The mouse wheel steps through integer art zooms up to 4× plus the fit level, around the
/// cursor; right/middle-drag and WASD/arrows pan; C returns to the default view. Panning is clamped to the valley and its
/// meadow, and the farthest zoom to <see cref="FarthestValleys"/> valley heights and to the drawn countryside (F1).
/// Also does screen shake via <see cref="Camera2D.Offset"/>.
/// </summary>
public sealed partial class CameraRig : Camera2D
{
    /// <summary>The furthest the wheel pulls back: art at 1× (world units per art pixel 2 → zoom 0.5).</summary>
    public const float MinZoom = 0.5f;

    /// <summary>
    /// The farthest zoom shows at most this many valley heights (or widths): beyond that the town is a speck in the
    /// woods. 1× art at 1280×720 and 1920×1080, 2× at 2560×1440.
    /// </summary>
    public const float FarthestValleys = 2.3f;

    /// <summary>Integer art zooms the wheel steps through (plus the fit level).</summary>
    public const int MaxArtZoom = 4;

    private const double FocusHoldSeconds = 12;
    private const float PanSpeed = 700;
    private const float Epsilon = 0.001f;

    /// <summary>World pixels kept back from the countryside's edge: a screen shake must not show it either.</summary>
    private const float EdgeSpare = 64;

    private readonly float[] _levels = new float[MaxArtZoom + 1];
    private Rect2 _valley = new(0, 0, 896, 704);
    private Rect2 _countryside = new(-2112, -896, 5120, 2496);
    private float _worldPerArtPixel = 2;
    private float _margin = 32;
    private bool _auto = true;
    private Vector2 _targetPosition;
    private double _focusUntil;
    private float _shakeTime;
    private float _shakeStrength;

    /// <summary>Physical pixels per logical (UI) pixel of the window – 1.5 at 1920×1080 under canvas_items stretch.</summary>
    public float PixelScale { get; set; } = 1;

    /// <summary>Logical screen pixels per world unit (what the HUD and screen-space overlays think in).</summary>
    public float ScreenZoom => Zoom.X / PixelScale;

    /// <summary>Physical screen pixels per source art pixel (2 = every art pixel is 2 × 2 screen pixels).</summary>
    public float ArtZoom => Zoom.X * _worldPerArtPixel;

    /// <summary>True from the player's first wheel, drag, key pan or board pick until C or a new world.</summary>
    public bool Manual => !_auto;

    /// <summary>Keyboard panning is off while a modal screen (the Verdict) is open.</summary>
    public bool InputEnabled { get; set; } = true;

    /// <summary>Where the camera is heading (the valley's centre, or a villager picked on the board).</summary>
    public Vector2 TargetPosition => _targetPosition;

    /// <summary>True while the camera is gliding to (and holding on) a point the player picked from a list.</summary>
    public bool Focused => Time.GetTicksMsec() / 1000.0 < _focusUntil;

    /// <summary>Sets the valley (world pixels, with a margin the view may show beyond it) and all the drawn <paramref name="countryside"/> for a new world and snaps to the default view.</summary>
    public void Configure(Rect2 valley, Rect2 countryside, float worldPerArtPixel, float margin)
    {
        _countryside = countryside;
        _valley = valley;
        _margin = margin;
        _worldPerArtPixel = worldPerArtPixel;
        ShowValley(instant: true);
    }

    /// <summary>Back to the default view of the whole valley (C). Gliding unless <paramref name="instant"/>.</summary>
    public void ShowValley(bool instant)
    {
        _auto = true;
        _focusUntil = 0;
        _targetPosition = _valley.GetCenter();
        SetZoom(DefaultZoom());
        if (instant)
        {
            Position = Clamp(_targetPosition);
            ForceUpdateScroll();
        }
    }

    /// <summary>The zoom that fits the whole valley into the map viewport.</summary>
    public float FitZoom()
    {
        var view = GetViewportRect().Size;
        return Mathf.Max(0.01f, Mathf.Min(view.X / _valley.Size.X, view.Y / _valley.Size.Y));
    }

    /// <summary>D90's rule: the largest integer art zoom ≥ 2× that shows the whole valley, else the fit zoom.</summary>
    public float DefaultZoom()
    {
        var fit = FitZoom();
        var integer = Mathf.Min(MaxArtZoom, Mathf.Floor((fit * _worldPerArtPixel) + Epsilon));
        return integer >= 2 ? integer / _worldPerArtPixel : fit;
    }

    /// <summary>The farthest the view may pull back: useful (<see cref="FarthestValleys"/>) and never past the countryside.</summary>
    public float FarthestZoom()
    {
        var view = GetViewportRect().Size;
        return Mathf.Max(FitZoom() / FarthestValleys, Mathf.Max(view.X / (_countryside.Size.X - EdgeSpare), view.Y / (_countryside.Size.Y - EdgeSpare)));
    }

    /// <summary>The wheel's zoom levels, smallest first: integer art zooms from the farthest to 4× and the fit level (unless it equals one of them).</summary>
    public ReadOnlySpan<float> ZoomLevels()
    {
        var farthest = FarthestZoom();
        var count = 0;
        for (var k = 1; k <= MaxArtZoom; k++)
        {
            if ((k / _worldPerArtPixel) + Epsilon >= farthest || k == MaxArtZoom)
            {
                _levels[count++] = k / _worldPerArtPixel;
            }
        }

        var fit = FitZoom();
        for (var i = 0; i < count; i++)
        {
            if (Mathf.Abs(_levels[i] - fit) <= Epsilon)
            {
                return new ReadOnlySpan<float>(_levels, 0, count);
            }
        }

        var at = count;
        while (at > 0 && _levels[at - 1] > fit)
        {
            _levels[at] = _levels[at - 1];
            at--;
        }

        _levels[at] = fit;
        return new ReadOnlySpan<float>(_levels, 0, count + 1);
    }

    /// <summary>One wheel notch: the next zoom level in or out, keeping the world point under <paramref name="viewportPoint"/> still.</summary>
    public void StepZoom(int direction, Vector2 viewportPoint)
    {
        var current = Zoom.X;
        var next = current;
        foreach (var level in ZoomLevels())
        {
            if (direction > 0 && level > current + Epsilon)
            {
                next = level;
                break;
            }

            if (direction < 0 && level < current - Epsilon)
            {
                next = level;
            }
        }

        if (Mathf.Abs(next - current) > Epsilon)
        {
            ZoomTo(next, viewportPoint);
        }
    }

    /// <summary>Sets <paramref name="zoom"/> keeping the world point under <paramref name="viewportPoint"/> still (the player takes control).</summary>
    public void ZoomTo(float zoom, Vector2 viewportPoint)
    {
        var before = GetCanvasTransform().AffineInverse() * viewportPoint;
        SetZoom(zoom);
        ForceUpdateScroll();
        var after = GetCanvasTransform().AffineInverse() * viewportPoint;
        Position = Clamp(Position + before - after);
        ForceUpdateScroll();
        TakeControl();
    }

    /// <summary>Puts the view at <paramref name="zoom"/> centred on <paramref name="worldPoint"/> at once (as far as the clamp allows).</summary>
    public void LookAt(Vector2 worldPoint, float zoom)
    {
        SetZoom(zoom);
        Position = Clamp(worldPoint);
        ForceUpdateScroll();
        TakeControl();
    }

    /// <summary>Drags the view by a distance in logical screen pixels.</summary>
    public void PanBy(Vector2 screenDelta)
    {
        Position = Clamp(Position - (screenDelta * PixelScale / Zoom.X));
        TakeControl();
    }

    /// <summary>
    /// Glides to <paramref name="worldPoint"/> at the current zoom and holds there – used when the player picks a villager
    /// from the board, who may be off screen.
    /// </summary>
    public void FocusOn(Vector2 worldPoint)
    {
        _auto = false;
        _focusUntil = (Time.GetTicksMsec() / 1000.0) + FocusHoldSeconds;
        _targetPosition = worldPoint;
    }

    public void Shake(float strength, float seconds)
    {
        _shakeStrength = strength;
        _shakeTime = seconds;
    }

    public override void _Process(double delta)
    {
        var d = (float)delta;
        var pan = InputEnabled ? KeyboardPan() : Vector2.Zero;
        if (pan != Vector2.Zero)
        {
            Position = Clamp(Position + (pan.Normalized() * PanSpeed * PixelScale * d / Zoom.X));
            TakeControl();
        }

        if (_auto)
        {
            // Follows window resizes: the default zoom is recomputed from the viewport each frame (no allocation).
            SetZoom(DefaultZoom());
        }
        else
        {
            SetZoom(Zoom.X); // a bigger window may not show past the countryside at the old zoom
            Position = Clamp(Position);
        }

        if (_auto || Focused)
        {
            var k = 1 - Mathf.Exp(-d * 2.5f);
            var next = Position.Lerp(_targetPosition, k);
            Position = Clamp(next.DistanceTo(_targetPosition) < 0.5f ? _targetPosition : next);
        }

        if (_shakeTime > 0)
        {
            _shakeTime -= d;
            Offset = new Vector2((float)GD.RandRange(-1.0, 1.0), (float)GD.RandRange(-1.0, 1.0)) * _shakeStrength * PixelScale / Zoom.X;
        }
        else if (Offset != Vector2.Zero)
        {
            Offset = Vector2.Zero;
        }
    }

    /// <summary>
    /// Keeps the view on the valley (plus a tile of margin): centred on an axis where the view is wider than the valley,
    /// otherwise the view's edges stay inside it.
    /// </summary>
    private Vector2 Clamp(Vector2 centre)
    {
        var bounds = _valley.Grow(_margin);
        var half = GetViewportRect().Size / Zoom.X / 2;
        var land = _countryside.Grow(-EdgeSpare / 2);
        return new Vector2(
            ClampAxis(ClampAxis(centre.X, bounds.Position.X, bounds.End.X, half.X), land.Position.X, land.End.X, half.X),
            ClampAxis(ClampAxis(centre.Y, bounds.Position.Y, bounds.End.Y, half.Y), land.Position.Y, land.End.Y, half.Y));
    }

    private static float ClampAxis(float value, float min, float max, float half) =>
        max - min <= half * 2 ? (min + max) / 2 : Mathf.Clamp(value, min + half, max - half);

    private void SetZoom(float zoom)
    {
        zoom = Mathf.Max(zoom, FarthestZoom());
        if (Mathf.Abs(Zoom.X - zoom) > Epsilon / 10)
        {
            Zoom = new Vector2(zoom, zoom);
        }
    }

    private static Vector2 KeyboardPan()
    {
        var pan = Vector2.Zero;
        if (Input.IsKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left)) pan.X -= 1;
        if (Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right)) pan.X += 1;
        if (Input.IsKeyPressed(Key.W) || Input.IsKeyPressed(Key.Up)) pan.Y -= 1;
        if (Input.IsKeyPressed(Key.S) || Input.IsKeyPressed(Key.Down)) pan.Y += 1;
        return pan;
    }

    private void TakeControl()
    {
        _auto = false;
        _focusUntil = 0;
        _targetPosition = Position;
    }
}
