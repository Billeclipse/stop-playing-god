using Godot;
using Spg.Core.Model;

namespace StopPlayingGod.Tests.Spike;

/// <summary>
/// "Game thing → picture" for one art family (design-v0.3 §A5) in the G0 spike. In G0 it drew the same town through
/// Tiny and Ninja Adventure packs; only <see cref="TinyPack"/> is left (D91), and the game uses SpriteCatalog. A null
/// answer means the pack has no picture for that thing (an inventory gap).
/// </summary>
public abstract class SpikePack
{
    /// <summary>Grid size in source pixels; both families are 16 × 16.</summary>
    public const int Tile = 16;

    public abstract string Name { get; }

    public abstract SpikeSprite Grass(int hash);

    public abstract SpikeSprite Path(int hash);

    public abstract SpikeSprite Water(int hash);

    /// <summary>A forest tile chosen by which neighbours are forest too (a 9-slice); null = draw single trees instead.</summary>
    public abstract SpikeSprite? Forest(bool north, bool east, bool south, bool west);

    public abstract SpikeSprite Tree(int variant);

    public abstract SpikeSprite Rock(int variant);

    /// <summary>The paved plaza around its centre tile, dx and dy in -1..1.</summary>
    public abstract SpikeSprite Plaza(int dx, int dy);

    public abstract SpikeSprite PlazaCentre { get; }

    /// <summary>Field ground for column <paramref name="column"/>; <paramref name="row"/> is 0 top, 1 middle, 2 bottom.</summary>
    public abstract SpikeSprite FieldGround(int column, int row, int season);

    /// <summary>The crop on a field tile in season 0 spring … 3 winter; null = bare.</summary>
    public abstract SpikeSprite? Crop(int column, int season);

    public abstract SpikeComposite House { get; }

    /// <summary>Building site by progress stage 0, 1, 2.</summary>
    public abstract SpikeComposite Construction(int stage);

    public abstract SpikeComposite Ruin { get; }

    /// <summary>Modulate for the ruin (a tint when the pack has no ruin sprite).</summary>
    public abstract Color RuinTint { get; }

    public abstract SpikeComposite Temple { get; }

    public abstract SpikeSprite StockpilePiece(int index);

    public abstract SpikeSprite Person(LifeStage stage, Sex sex, int id);

    /// <summary>True when people get a per-id colour tint (Tiny has few bodies).</summary>
    public abstract bool TintPeople { get; }

    public abstract SpikeSprite? Emote(SpikeEmote kind);

    /// <summary>A small icon drawn inside an empty balloon when the pack has no balloon for it (two pieces).</summary>
    public virtual SpikeSprite? EmoteIcon(SpikeEmote kind) => null;

    protected static Texture2D Load(string path) => GD.Load<Texture2D>(path) ?? throw new InvalidOperationException($"Missing texture {path}");

    /// <summary>Tile <paramref name="index"/> of a Kenney packed sheet (12 columns, no spacing).</summary>
    protected static SpikeSprite Cell(Texture2D sheet, int index) =>
        new(sheet, new Rect2((index % 12) * Tile, (index / 12) * Tile, Tile, Tile));

    /// <summary>A block of tiles at grid (x, y), w × h tiles.</summary>
    protected static SpikeSprite At(Texture2D sheet, int x, int y, int w = 1, int h = 1) =>
        new(sheet, new Rect2(x * Tile, y * Tile, w * Tile, h * Tile));

    protected static SpikeSprite Whole(Texture2D texture) => new(texture, new Rect2(Vector2.Zero, texture.GetSize()));
}
