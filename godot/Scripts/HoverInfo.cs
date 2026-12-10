using Godot;

namespace StopPlayingGod;

/// <summary>Tooltip that follows the mouse and explains whatever is under it (villager, house, temple, fields…), in the theme's tooltip panel (D94).</summary>
public sealed partial class HoverInfo : CanvasLayer
{
    private PanelContainer _panel = null!;
    private Label _label = null!;

    public override void _Ready()
    {
        Layer = 30;
        _panel = Ui.Panel("TooltipPanel");
        _panel.MouseFilter = Control.MouseFilterEnum.Ignore;
        _panel.Visible = false;
        _label = Ui.Label(string.Empty, Ui.ProseSize, Palette.Text);
        _label.MouseFilter = Control.MouseFilterEnum.Ignore;
        _panel.AddChild(_label);
        AddChild(_panel);
    }

    /// <summary>Shows <paramref name="text"/> next to <paramref name="screenPoint"/>, or hides the tooltip when null.</summary>
    public void Show(string? text, Vector2 screenPoint)
    {
        if (text is null)
        {
            if (_panel.Visible)
            {
                _panel.Visible = false;
            }

            return;
        }

        if (_label.Text != text)
        {
            _label.Text = text;
            _panel.ResetSize();
        }

        var viewport = _panel.GetViewportRect().Size;
        var pos = screenPoint + new Vector2(18, 14);
        if (pos.X + _panel.Size.X > viewport.X - 4)
        {
            pos.X = screenPoint.X - _panel.Size.X - 12;
        }

        if (pos.Y + _panel.Size.Y > viewport.Y - 4)
        {
            pos.Y = screenPoint.Y - _panel.Size.Y - 8;
        }

        _panel.Position = pos;
        if (!_panel.Visible)
        {
            _panel.Visible = true;
        }
    }
}
