using Godot;

namespace StopPlayingGod;

/// <summary>
/// The look of a lost town (D80, D93): a desaturated, darker map from the moment Core's <c>IsLost</c> is true – read
/// every frame, no new rule. A full-screen rect with <c>res://art/lost.gdshader</c> in a canvas layer of the map viewport,
/// between the world (with its night tint) and the effects/emotes layer; hidden – and free – while the town stands.
/// Empty houses standing dark (<see cref="BuildingsLayer.Lost"/>) and the burned ruins are the rest of the look.
/// </summary>
public sealed partial class LostLook : CanvasLayer
{
    public const string ShaderPath = "res://art/lost.gdshader";

    private readonly ColorRect _rect = new() { Name = "LostShade", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };

    public LostLook()
    {
        Layer = 1;
        _rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_rect);
    }

    /// <summary>Is the lost-town palette on?</summary>
    public bool Active => _rect.Visible;

    /// <summary>The shader material (the SmokeTest checks it loaded).</summary>
    public ShaderMaterial? Material => _rect.Material as ShaderMaterial;

    /// <summary>Loads the shader; <paramref name="shade"/> is the catalog's <c>map.lost</c> tint.</summary>
    public void Setup(Color shade)
    {
        var shader = GD.Load<Shader>(ShaderPath) ?? throw new InvalidOperationException($"{ShaderPath} does not load");
        var material = new ShaderMaterial { Shader = shader };
        material.SetShaderParameter("shade", new Vector3(shade.R, shade.G, shade.B));
        _rect.Material = material;
    }

    /// <summary>On when Core says the town is lost, off otherwise (a new world).</summary>
    public void Show(bool lost)
    {
        if (_rect.Visible != lost)
        {
            _rect.Visible = lost;
        }
    }
}
