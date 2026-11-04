using Godot;

namespace StopPlayingGod;

/// <summary>
/// Screen-level juice: shake (Smite), red flash (riots/fires) and the white fade of THE RESET. Driven by timers in
/// <see cref="_Process"/> rather than Tween objects, so effects never allocate and nothing is left alive at quit.
/// </summary>
public sealed partial class ScreenFx : CanvasLayer
{
    private const float FlashFadePerSecond = 0.8f;
    private const float FadeOutShare = 0.6f;

    private ColorRect _flash = null!;
    private ColorRect _fade = null!;
    private Node2D? _shakeTarget;
    private Vector2 _shakeOrigin;
    private float _shakeTime;
    private float _shakeStrength;
    private float _flashAlpha;
    private FadePhase _fadePhase;
    private float _fadeAlpha;
    private float _fadeSeconds = 1;
    private Action? _atPeak;

    private enum FadePhase
    {
        None,
        In,
        Out,
    }

    public override void _Ready()
    {
        Layer = 50;
        _flash = MakeOverlay(new Color(1, 0.1f, 0.05f, 0));
        _fade = MakeOverlay(new Color(1, 1, 1, 0));
    }

    public void SetShakeTarget(Node2D target)
    {
        _shakeTarget = target;
        _shakeOrigin = target.Position;
    }

    public void Shake(float strength = 8, float seconds = 0.35f)
    {
        _shakeStrength = strength;
        _shakeTime = seconds;
    }

    public void FlashRed(float alpha = 0.25f) => _flashAlpha = Mathf.Max(_flashAlpha, alpha);

    /// <summary>Fades to white, calls <paramref name="atPeak"/>, then fades back.</summary>
    public void WhiteFade(Action atPeak, float seconds = 1.2f)
    {
        _atPeak = atPeak;
        _fadeSeconds = Mathf.Max(0.001f, seconds);
        _fadePhase = FadePhase.In;
    }

    public override void _Process(double delta)
    {
        var d = (float)delta;
        UpdateShake(d);

        if (_flashAlpha > 0)
        {
            _flashAlpha = Mathf.Max(0, _flashAlpha - (d * FlashFadePerSecond));
            _flash.Color = _flash.Color with { A = _flashAlpha };
        }

        UpdateFade(d);
    }

    private void UpdateShake(float delta)
    {
        if (_shakeTarget is null)
        {
            return;
        }

        if (_shakeTime > 0)
        {
            _shakeTime -= delta;
            var offset = new Vector2((float)GD.RandRange(-1.0, 1.0), (float)GD.RandRange(-1.0, 1.0)) * _shakeStrength;
            _shakeTarget.Position = _shakeOrigin + offset;
        }
        else if (_shakeTarget.Position != _shakeOrigin)
        {
            _shakeTarget.Position = _shakeOrigin;
        }
    }

    private void UpdateFade(float delta)
    {
        switch (_fadePhase)
        {
            case FadePhase.In:
                _fadeAlpha = Mathf.Min(1, _fadeAlpha + (delta / _fadeSeconds));
                if (_fadeAlpha >= 1)
                {
                    _fadePhase = FadePhase.Out;
                    var callback = _atPeak;
                    _atPeak = null;
                    callback?.Invoke();
                }

                break;
            case FadePhase.Out:
                _fadeAlpha = Mathf.Max(0, _fadeAlpha - (delta / (_fadeSeconds * FadeOutShare)));
                if (_fadeAlpha <= 0)
                {
                    _fadePhase = FadePhase.None;
                }

                break;
            default:
                return;
        }

        _fade.Color = _fade.Color with { A = _fadeAlpha };
    }

    private ColorRect MakeOverlay(Color colour)
    {
        var rect = new ColorRect { Color = colour, MouseFilter = Control.MouseFilterEnum.Ignore };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(rect);
        return rect;
    }
}
