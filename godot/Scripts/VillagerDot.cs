using Godot;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>One villager on screen: a coloured circle (by age group) that glides between tiles.</summary>
public sealed partial class VillagerDot : Node2D
{
    private const float MoveSeconds = 0.6f;
    private Tween? _move;
    private Vector2 _target;
    private Color _colour = Palette.Adult;
    private bool _selected;
    private float _radius = 4;

    public int VillagerId { get; private set; }

    public void Init(Villager villager, Vector2 position, float radius)
    {
        VillagerId = villager.Id;
        _radius = radius;
        Position = position;
        _target = position;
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

        _target = target;
        _move?.Kill();
        _move = CreateTween();
        _move.TweenProperty(this, "position", target, MoveSeconds).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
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
    public void FlashLawBroken()
    {
        Modulate = Palette.LawBroken * 1.6f;
        var tween = CreateTween();
        tween.TweenProperty(this, "modulate", Colors.White, 0.5f);
    }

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
