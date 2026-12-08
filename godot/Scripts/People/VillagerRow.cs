using Godot;

namespace StopPlayingGod;

/// <summary>
/// The villagers whose feet are on one tile row, drawn by one canvas item with the palette-swap material. One node per
/// row inside the y-sorted world node lets people sort against houses and trees (D92) while still being drawn in a
/// batch, not one node per villager. <see cref="Node2D.Position"/>.Y is the row's top + 0.5 px, so someone standing on
/// the line where a house meets the ground is drawn in front of it.
/// </summary>
public sealed partial class VillagerRow : Node2D
{
    private readonly List<Walker> _walkers = new();
    private VillagersLayer _owner = null!;

    public int Count => _walkers.Count;

    public IReadOnlyList<Walker> Walkers => _walkers;

    public void Attach(VillagersLayer owner, ShaderMaterial material)
    {
        _owner = owner;
        Material = material;
    }

    public void Clear() => _walkers.Clear();

    public void Add(Walker walker) => _walkers.Add(walker);

    public void Sort(Comparison<Walker> byY) => _walkers.Sort(byY);

    public override void _Draw()
    {
        var origin = new Vector2(0, Position.Y);
        foreach (var w in _walkers)
        {
            _owner.Paint(this, w, origin);
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
