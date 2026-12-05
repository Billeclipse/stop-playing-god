using Godot;
using Spg.Core.Model;

namespace StopPlayingGod.Tests.Spike;

/// <summary>
/// Kenney's Tiny family (Tiny Town + Tiny Farm + Tiny Dungeon + Emotes Pack), indices into each packed sheet as
/// listed in docs/art-inventory.md. Water and fire have no tile in the family: water is a small generated tile in
/// the family's palette (the fallback G1 would use).
/// </summary>
public sealed class TinyPack : SpikePack
{
    private static readonly int[][] CropStages =
    [
        [64, 65, 66, 67], // wheat: sprout, growing, ripe, withered
        [28, 29, 30, 31], // corn
        [52, 53, 54, 55], // cabbage
        [40, 41, 42, 43], // tomato
        [64, 65, 66, 67],
        [16, 17, 18, 19], // turnip
    ];

    private static readonly int[] Trees = [4, 16, 28, 4, 16, 27, 15];
    private static readonly int[] Stock = [11, 96, 47, 85, 23, 97];

    private readonly Texture2D _town = Load("res://assets/tiny-town/tilemap_packed.png");
    private readonly Texture2D _farm = Load("res://assets/tiny-farm/tilemap_packed.png");
    private readonly Texture2D _dungeon = Load("res://assets/tiny-dungeon/tilemap_packed.png");
    private readonly Texture2D _water = MakeWater();
    private readonly Dictionary<SpikeEmote, Texture2D> _emotes = new();

    public TinyPack()
    {
        House = new SpikeComposite(new Vector2(32, 32),
        [
            new SpikePiece(new Vector2(0, 0), Cell(_town, 60), Roof: true),
            new SpikePiece(new Vector2(16, 0), Cell(_town, 62), Roof: true),
            new SpikePiece(new Vector2(0, 16), Cell(_town, 84)),
            new SpikePiece(new Vector2(16, 16), Cell(_town, 85)),
        ]);
        Ruin = new SpikeComposite(new Vector2(32, 32),
        [
            new SpikePiece(new Vector2(0, 16), Cell(_town, 72)),
            new SpikePiece(new Vector2(16, 16), Cell(_town, 74)),
            new SpikePiece(new Vector2(8, 4), Cell(_town, 106)),
        ]);
        Temple = new SpikeComposite(new Vector2(48, 48),
        [
            new SpikePiece(new Vector2(16, 0), Cell(_town, 125)),
            new SpikePiece(new Vector2(0, 16), Cell(_town, 48)),
            new SpikePiece(new Vector2(16, 16), Cell(_town, 63)),
            new SpikePiece(new Vector2(32, 16), Cell(_town, 50)),
            new SpikePiece(new Vector2(0, 32), Cell(_town, 76)),
            new SpikePiece(new Vector2(16, 32), Cell(_town, 90)),
            new SpikePiece(new Vector2(32, 32), Cell(_town, 79)),
            new SpikePiece(new Vector2(-16, 32), Cell(_dungeon, 65)),
            new SpikePiece(new Vector2(48, 32), Cell(_dungeon, 65)),
        ]);

        foreach (var (kind, file) in new[]
                 {
                     (SpikeEmote.Heart, "heart"), (SpikeEmote.Anger, "anger"), (SpikeEmote.Alert, "exclamation"),
                     (SpikeEmote.Question, "question"), (SpikeEmote.Sleep, "sleeps"), (SpikeEmote.Sad, "faceSad"),
                     (SpikeEmote.Music, "music"), (SpikeEmote.Food, "_"),
                 })
        {
            _emotes[kind] = Load($"res://assets/emotes-pack/emote_{file}.png");
        }
    }

    public override string Name => "Tiny family (Kenney)";

    public override SpikeComposite House { get; }

    public override SpikeComposite Ruin { get; }

    public override Color RuinTint => new(0.45f, 0.4f, 0.38f);

    public override SpikeComposite Temple { get; }

    public override bool TintPeople => true;

    public override SpikeSprite PlazaCentre => Cell(_town, 104);

    public override SpikeSprite Grass(int hash) => (hash % 100) switch
    {
        < 5 => Cell(_town, 2),
        < 28 => Cell(_town, 1),
        _ => Cell(_town, 0),
    };

    public override SpikeSprite Path(int hash) => Cell(_town, hash % 7 == 0 ? 40 : 25);

    public override SpikeSprite Water(int hash) => new(_water, new Rect2((hash % 2) * Tile, 0, Tile, Tile));

    public override SpikeSprite? Forest(bool north, bool east, bool south, bool west)
    {
        var row = !north ? 0 : !south ? 2 : 1;
        var col = !west ? 0 : !east ? 2 : 1;
        return Cell(_town, (row == 0 ? 6 : row == 1 ? 18 : 30) + col);
    }

    public override SpikeSprite Tree(int variant) => Cell(_town, Trees[variant % Trees.Length]);

    public override SpikeSprite Rock(int variant) => Cell(_farm, variant % 3 == 0 ? 89 : 77);

    public override SpikeSprite Plaza(int dx, int dy) => Cell(_town, (dy < 0 ? 96 : dy == 0 ? 108 : 120) + dx + 1);

    public override SpikeSprite FieldGround(int column, int row, int season) =>
        Cell(_farm, (row == 0 ? 12 : row == 1 ? 24 : 36) + (column % 2));

    public override SpikeSprite? Crop(int column, int season) => Cell(_farm, CropStages[column % CropStages.Length][season]);

    public override SpikeComposite Construction(int stage) => stage switch
    {
        0 => new SpikeComposite(new Vector2(32, 32),
        [
            new SpikePiece(new Vector2(0, 16), Cell(_town, 106)),
            new SpikePiece(new Vector2(16, 16), Cell(_farm, 76)),
        ]),
        1 => new SpikeComposite(new Vector2(32, 32),
        [
            new SpikePiece(new Vector2(0, 16), Cell(_town, 72)),
            new SpikePiece(new Vector2(16, 16), Cell(_town, 74)),
            new SpikePiece(new Vector2(8, 4), Cell(_town, 106)),
        ]),
        _ => new SpikeComposite(new Vector2(32, 32),
        [
            new SpikePiece(new Vector2(0, 0), Cell(_town, 60)),
            new SpikePiece(new Vector2(16, 0), Cell(_town, 62)),
            new SpikePiece(new Vector2(0, 16), Cell(_town, 72)),
            new SpikePiece(new Vector2(16, 16), Cell(_town, 74)),
        ]),
    };

    public override SpikeSprite StockpilePiece(int index) => Cell(_farm, Stock[index % Stock.Length]);

    /// <summary>Tiny Dungeon has five plain townsfolk and no children: children reuse the adult body at ~75 %.</summary>
    public override SpikeSprite Person(LifeStage stage, Sex sex, int id) => (stage, sex) switch
    {
        (LifeStage.Elder, Sex.Male) => Cell(_dungeon, 86),
        (LifeStage.Elder, Sex.Female) => Cell(_dungeon, 100),
        (_, Sex.Female) => Cell(_dungeon, 99),
        _ => Cell(_dungeon, id % 2 == 0 ? 85 : 98),
    };

    public override SpikeSprite? Emote(SpikeEmote kind) => Whole(_emotes[kind]);

    /// <summary>The Emotes Pack has no food balloon: an empty balloon plus Tiny Farm's wheat sheaf.</summary>
    public override SpikeSprite? EmoteIcon(SpikeEmote kind) => kind == SpikeEmote.Food ? Cell(_farm, 68) : null;

    /// <summary>Two 16 × 16 water tiles in the Tiny palette (no water tile exists in the family).</summary>
    private static ImageTexture MakeWater()
    {
        var image = Image.CreateEmpty(Tile * 2, Tile, false, Image.Format.Rgba8);
        var deep = new Color("4f8fba");
        var light = new Color("73b7dc");
        image.Fill(deep);
        for (var t = 0; t < 2; t++)
        {
            for (var k = 0; k < 3; k++)
            {
                var y = 3 + (k * 5) + t;
                var x0 = ((k * 7) + (t * 5)) % 10;
                for (var x = x0; x < x0 + 4; x++)
                {
                    image.SetPixel((t * Tile) + x, y, light);
                }
            }
        }

        return ImageTexture.CreateFromImage(image);
    }
}
