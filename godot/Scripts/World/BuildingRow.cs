using Godot;

namespace StopPlayingGod;

/// <summary>
/// The building sprites that meet the ground on one line (<see cref="Node2D.Position"/>.Y = their base). One node per
/// base line, inside the y-sorted world node, is what lets people behind a house be hidden by it and people in front of
/// it cover it (D92) – a single canvas item for all buildings could not interleave with the villagers.
/// </summary>
public sealed partial class BuildingRow : Node2D
{
    private readonly List<PlacedSprite> _sprites = new();
    private float _artScale = 2;

    public int Count => _sprites.Count;

    public void Begin(float artScale)
    {
        _artScale = artScale;
        _sprites.Clear();
    }

    public void Add(PlacedSprite sprite) => _sprites.Add(sprite);

    public override void _Draw()
    {
        var origin = new Vector2(0, Position.Y);
        foreach (var p in _sprites)
        {
            p.Sprite.Draw(this, p.TopLeft - origin, _artScale, p.Modulate);
        }
    }
}
