using Godot;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// Villager bodies, activity props and the palette-swap material, all from the sprite catalog (D92). One canvas item
/// draws many villagers, so the per-villager look cannot be a shader uniform: <see cref="Encode"/> packs hair, clothes,
/// body and draw mode into the draw call's modulate colour, which <c>res://art/villager.gdshader</c> decodes.
/// </summary>
public sealed class VillagerArt
{
    public const string ShaderPath = "res://art/villager.gdshader";

    /// <summary>Palette slots in the shader (hair and clothes each).</summary>
    public const int PaletteSize = 8;

    private readonly IReadOnlyList<SpriteSet> _men;
    private readonly SpriteSet _woman;
    private readonly SpriteSet _elderMan;
    private readonly SpriteSet _elderWoman;

    public VillagerArt(SpriteCatalog catalog)
    {
        _men = catalog.Family(SpriteKeys.Man);
        _woman = catalog.Family(SpriteKeys.Woman)[0];
        _elderMan = catalog.Family(SpriteKeys.ElderMan)[0];
        _elderWoman = catalog.Family(SpriteKeys.ElderWoman)[0];
        Gather = catalog.Get(SpriteKeys.PropGather);
        Build = catalog.Get(SpriteKeys.PropBuild);
        Eat = catalog.Get(SpriteKeys.PropEat);
        CrowdCap = catalog.People.CrowdCap;
        ChildScale = catalog.People.ChildScale;
        Material = new ShaderMaterial { Shader = GD.Load<Shader>(ShaderPath) ?? throw new InvalidOperationException($"{ShaderPath} does not load") };
        Material.SetShaderParameter("hair", Palette3(catalog, SpriteKeys.HairTint));
        Material.SetShaderParameter("clothes", Palette3(catalog, SpriteKeys.ClothesTint));
        Material.SetShaderParameter("selected_colour", Rgb(catalog.Tint(SpriteKeys.SelectedTint)));
        Material.SetShaderParameter("hover_colour", Rgb(catalog.Tint(SpriteKeys.HoverTint)));
        Material.SetShaderParameter("lawbreak_colour", Rgb(catalog.Tint(SpriteKeys.LawBreakTint)));
    }

    /// <summary>How the shader draws a sprite.</summary>
    public enum Mode
    {
        Recolour = 0,
        Selected = 1,
        Hover = 2,
        LawBreak = 3,
        Plain = 4,
    }

    public SpriteSet Gather { get; }

    public SpriteSet Build { get; }

    public SpriteSet Eat { get; }

    /// <summary>At most this many people drawn per tile (catalog <c>people.crowdCap</c>).</summary>
    public int CrowdCap { get; }

    /// <summary>Children are their sex's adult body at this scale.</summary>
    public float ChildScale { get; }

    /// <summary>The palette-swap material every villager row uses.</summary>
    public ShaderMaterial Material { get; }

    /// <summary>The body for a stage and sex (children share the adult body) and its shader body kind.</summary>
    public (SpriteSet Sprite, int Kind) Body(LifeStage stage, Sex sex, int id) => (stage, sex) switch
    {
        (LifeStage.Elder, Sex.Female) => (_elderWoman, 3),
        (LifeStage.Elder, _) => (_elderMan, 2),
        (_, Sex.Female) => (_woman, 1),
        _ => (_men[(int)((uint)id % (uint)_men.Count)], 0),
    };

    /// <summary>The prop held while doing <paramref name="activity"/>, if any.</summary>
    public SpriteSet? Prop(Activity activity) => activity switch
    {
        Activity.GatherFood => Gather,
        Activity.Build => Build,
        Activity.Eat or Activity.StealFood => Eat,
        _ => null,
    };

    /// <summary>Hair colour slot from the id hash (Art.HairFor's idea, kept).</summary>
    public static int HairFor(int id) => (int)((uint)id * 40503u % PaletteSize);

    /// <summary>Clothes colour slot from a second, independent hash.</summary>
    public static int ClothesFor(int id) => (int)(((uint)id * 2654435761u >> 7) % PaletteSize);

    /// <summary>The modulate "colour" the villager shader decodes (see its header).</summary>
    public static Color Encode(int hair, int clothes, int kind, Mode mode, float alpha = 1) =>
        new((hair + (8 * kind)) / 255f, clothes / 255f, (int)mode / 255f, alpha);

    private static Vector3[] Palette3(SpriteCatalog catalog, string key)
    {
        var colours = new Vector3[PaletteSize];
        for (var i = 0; i < PaletteSize; i++)
        {
            colours[i] = Rgb(catalog.Tint(key, i));
        }

        return colours;
    }

    private static Vector3 Rgb(Color c) => new(c.R, c.G, c.B);
}
