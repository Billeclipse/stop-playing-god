using Godot;

namespace StopPlayingGod;

/// <summary>Screen-level juice: shake (Smite), red flash (riots/fires) and the white fade of THE RESET.</summary>
public sealed partial class ScreenFx : CanvasLayer
{
    private ColorRect _flash = null!;
    private ColorRect _fade = null!;
    private Node2D? _shakeTarget;
    private Vector2 _shakeOrigin;
    private float _shakeTime;
    private float _shakeStrength;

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

    public void FlashRed(float alpha = 0.25f)
    {
        _flash.Color = _flash.Color with { A = alpha };
        CreateTween().TweenProperty(_flash, "color:a", 0f, 0.4f);
    }

    /// <summary>Fades to white, calls <paramref name="atPeak"/>, then fades back.</summary>
    public void WhiteFade(Action atPeak, float seconds = 1.2f)
    {
        var tween = CreateTween();
        tween.TweenProperty(_fade, "color:a", 1f, seconds);
        tween.TweenCallback(Callable.From(atPeak));
        tween.TweenProperty(_fade, "color:a", 0f, seconds * 0.6f);
    }

    public override void _Process(double delta)
    {
        if (_shakeTarget is null)
        {
            return;
        }

        if (_shakeTime > 0)
        {
            _shakeTime -= (float)delta;
            var offset = new Vector2((float)GD.RandRange(-1.0, 1.0), (float)GD.RandRange(-1.0, 1.0)) * _shakeStrength;
            _shakeTarget.Position = _shakeOrigin + offset;
        }
        else if (_shakeTarget.Position != _shakeOrigin)
        {
            _shakeTarget.Position = _shakeOrigin;
        }
    }

    private ColorRect MakeOverlay(Color colour)
    {
        var rect = new ColorRect { Color = colour, MouseFilter = Control.MouseFilterEnum.Ignore };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(rect);
        return rect;
    }
}
