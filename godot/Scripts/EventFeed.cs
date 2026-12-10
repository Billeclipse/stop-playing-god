using Godot;

namespace StopPlayingGod;

/// <summary>
/// A short list of the latest notable events ("A house burned down"), newest first. Uses a fixed pool of labels
/// whose texts shift down – no nodes are created or freed while playing.
/// </summary>
public sealed partial class EventFeed : VBoxContainer
{
    private const int MaxLines = 9;
    private readonly Label[] _lines = new Label[MaxLines];
    private readonly string[] _texts = new string[MaxLines];
    private readonly Color[] _colours = new Color[MaxLines];

    public override void _Ready()
    {
        for (var i = 0; i < MaxLines; i++)
        {
            var label = Ui.Label(string.Empty, Ui.ProseSize, Palette.TextDim);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.CustomMinimumSize = new Vector2(270, 0);
            label.Visible = false;
            AddChild(label);
            _lines[i] = label;
            _texts[i] = string.Empty;
        }
    }

    /// <summary>The newest line (the smoke test reads it).</summary>
    public string Latest => _texts[0];

    public void Add(string text, Color? colour = null)
    {
        for (var i = MaxLines - 1; i > 0; i--)
        {
            _texts[i] = _texts[i - 1];
            _colours[i] = _colours[i - 1];
        }

        _texts[0] = text;
        _colours[0] = colour ?? Palette.TextDim;
        Render();
    }

    public void Clear()
    {
        Array.Fill(_texts, string.Empty);
        Render();
    }

    private void Render()
    {
        for (var i = 0; i < MaxLines; i++)
        {
            var label = _lines[i];
            if (label is null)
            {
                continue;
            }

            label.Text = _texts[i];
            label.AddThemeColorOverride("font_color", _colours[i]);
            label.Visible = _texts[i].Length > 0;
        }
    }
}
