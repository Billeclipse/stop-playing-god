using Godot;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// One villager on screen: a coloured circle (by age group) that glides between tiles and flashes red when it
/// breaks a law. Animated with plain timers advanced by <see cref="VillagersLayer"/> – no Tween objects, so a
/// town of hundreds allocates nothing per move or flash.
/// </summary>
public sealed partial class VillagerDot : Node2D
{
    private const float MoveSeconds = 0.6f;
    private const float FlashSeconds = 0.5f;
    private static readonly Color FlashColour = Palette.LawBroken * 1.6f;

    private Vector2 _from;
    private Vector2 _target;
    private float _move = 1;
    private float _flash;
    private Color _colour = Palette.Adult;
    private bool _selected;
    private float _radius = 4;

    public int VillagerId { get; private set; }

    public void Init(Villager villager, Vector2 position, float radius)
    {
        VillagerId = villager.Id;
        _radius = radius;
        Position = position;
        _from = position;
        _target = position;
        _move = 1;
        _colour = Palette.ForStage(villager.Stage);
    }

    public void UpdateFrom(Villager villager, Vector2 target)
    {
        var colour = Palette.ForStage(villager.Stage);
        if (colour != _colour)
        {
            _colour = colour;
            QueueRedraw();
        }

        if (target.DistanceSquaredTo(_target) < 0.01f)
        {
            return;
        }

        _from = Position;
        _target = target;
        _move = 0;
    }

    /// <summary>Advances movement and flash; called once per frame by the layer.</summary>
    public void Advance(float delta)
    {
        if (_move < 1)
        {
            _move = Mathf.Min(1, _move + (delta / MoveSeconds));
            var eased = (1 - Mathf.Cos(Mathf.Pi * _move)) / 2;
            Position = _from.Lerp(_target, eased);
        }

        if (_flash > 0)
        {
            _flash = Mathf.Max(0, _flash - delta);
            Modulate = Colors.White.Lerp(FlashColour, _flash / FlashSeconds);
        }
    }

    public bool Selected
    {
        get => _selected;
        set
        {
            if (_selected != value)
            {
                _selected = value;
                QueueRedraw();
            }
        }
    }

    /// <summary>Red flash when this villager breaks a law.</summary>
    public void FlashLawBroken() => _flash = FlashSeconds;

    public override void _Draw()
    {
        DrawCircle(Vector2.Zero, _radius, _colour);
        DrawArc(Vector2.Zero, _radius, 0, Mathf.Tau, 12, new Color(0, 0, 0, 0.5f), 1);
        if (_selected)
        {
            DrawArc(Vector2.Zero, _radius + 3, 0, Mathf.Tau, 20, Palette.Selection, 1.5f);
        }
    }
}
