using Godot;

namespace StopPlayingGod;

/// <summary>
/// The player's view of the valley. Starts close on the village and pulls back on its own as the town grows;
/// mouse wheel zooms (around the cursor), right/middle-drag and WASD/arrow keys pan, C re-centres. After the
/// player takes control, auto-framing waits, then only ever pulls back (never yanks the view in). Also does
/// screen shake via <see cref="Camera2D.Offset"/>.
/// </summary>
public sealed partial class CameraRig : Camera2D
{
    /// <summary>The furthest the view pulls back (by itself over a big town, or by the wheel).</summary>
    public const float MinZoom = 0.45f;
    private const float MaxZoom = 4f;
    private const double ManualHoldSeconds = 12;
    private const float PanSpeed = 700;

    private Vector2 _targetPosition;
    private float _targetZoom = 2;
    private double _manualUntil;
    private double _focusUntil;
    private float _shakeTime;
    private float _shakeStrength;

    /// <summary>Screen area hidden by the HUD on the right (side panel) and top (bar), in pixels.</summary>
    public Vector2 HudInset { get; set; } = new(300, 44);

    public bool Manual => Time.GetTicksMsec() / 1000.0 < _manualUntil;

    /// <summary>Keyboard panning is off while a modal screen (the Verdict) is open.</summary>
    public bool InputEnabled { get; set; } = true;

    /// <summary>
    /// Frames <paramref name="bounds"/> (world pixels) in the area not covered by the HUD. <paramref name="instant"/>
    /// snaps (new world). Otherwise it only pulls back when the town outgrows the view – it never zooms in by itself
    /// – and does nothing while the player is steering the camera.
    /// </summary>
    public void Frame(Rect2 bounds, bool instant)
    {
        var viewport = GetViewportRect().Size;
        var visible = new Vector2(Mathf.Max(200, viewport.X - HudInset.X), Mathf.Max(200, viewport.Y - HudInset.Y));
        var fit = Mathf.Clamp(Mathf.Min(visible.X / bounds.Size.X, visible.Y / bounds.Size.Y), MinZoom, MaxZoom);
        if (instant)
        {
            _manualUntil = 0;
            _targetZoom = fit;
        }
        else if (Manual || Focused)
        {
            return;
        }
        else
        {
            _targetZoom = Mathf.Min(_targetZoom, fit);
        }

        _targetPosition = bounds.GetCenter() + (new Vector2(HudInset.X / 2, -HudInset.Y / 2) / _targetZoom);
        if (instant)
        {
            Zoom = new Vector2(_targetZoom, _targetZoom);
            Position = _targetPosition;
        }
    }

    /// <summary>Where the camera is heading (the town's centre, or a villager picked on the board).</summary>
    public Vector2 TargetPosition => _targetPosition;

    /// <summary>True while the camera is gliding to (and holding on) a point the player picked from a list.</summary>
    public bool Focused => Time.GetTicksMsec() / 1000.0 < _focusUntil;

    /// <summary>
    /// Glides to <paramref name="worldPoint"/> at the current zoom and holds there (auto-framing waits) – used when the
    /// player picks a villager from the board, who may be off screen.
    /// </summary>
    public void FocusOn(Vector2 worldPoint)
    {
        _manualUntil = 0;
        _focusUntil = (Time.GetTicksMsec() / 1000.0) + ManualHoldSeconds;
        _targetPosition = worldPoint;
        _targetZoom = Zoom.X;
    }

    /// <summary>Re-centre and resume automatic framing (the next <see cref="Frame"/> call fits the town again).</summary>
    public void ResumeAuto()
    {
        _manualUntil = 0;
        _focusUntil = 0;
        _targetZoom = MaxZoom;
    }

    public void ZoomAt(float factor, Vector2 screenPoint)
    {
        var before = GetCanvasTransform().AffineInverse() * screenPoint;
        var zoom = Mathf.Clamp(Zoom.X * factor, MinZoom, MaxZoom);
        Zoom = new Vector2(zoom, zoom);
        ForceUpdateScroll();
        var after = GetCanvasTransform().AffineInverse() * screenPoint;
        Position += before - after;
        TakeControl();
    }

    public void PanBy(Vector2 screenDelta)
    {
        Position -= screenDelta / Zoom.X;
        TakeControl();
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
            Position += pan.Normalized() * PanSpeed * d / Zoom.X;
            TakeControl();
        }

        if (!Manual)
        {
            var k = 1 - Mathf.Exp(-d * 2.5f);
            Position = Position.Lerp(_targetPosition, k);
            var z = Mathf.Lerp(Zoom.X, _targetZoom, k);
            Zoom = new Vector2(z, z);
        }

        if (_shakeTime > 0)
        {
            _shakeTime -= d;
            Offset = new Vector2((float)GD.RandRange(-1.0, 1.0), (float)GD.RandRange(-1.0, 1.0)) * _shakeStrength / Zoom.X;
        }
        else if (Offset != Vector2.Zero)
        {
            Offset = Vector2.Zero;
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
        _focusUntil = 0;
        _manualUntil = (Time.GetTicksMsec() / 1000.0) + ManualHoldSeconds;
        _targetZoom = Zoom.X;
        _targetPosition = Position;
    }
}
