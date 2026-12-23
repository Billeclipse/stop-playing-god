using Godot;
using Spg.Core;
using Spg.Core.Board;
using Spg.Core.Config;

namespace StopPlayingGod;

/// <summary>
/// The villager board: a collapsible, scrollable list of every villager (sorted by Core's <see cref="VillagerBoard"/>)
/// with the town's mood at the top. Clicking a row raises <see cref="VillagerChosen"/>, and <see cref="Main"/>
/// selects that villager exactly as a click on the map would – Smite still goes through the selection and the Smite
/// button/key. Queries Core at most twice a second; the rows are a fixed pool of <see cref="VillagerBoardRowView"/>
/// re-bound to whatever is scrolled into view, so nothing is allocated per frame. Drawn on the theme's panel box with a
/// KenPixel title, themed sort buttons and scroll bar and Pixel UI fold arrows (D94).
/// </summary>
public sealed partial class VillagerBoardPanel : Control
{
    public const float OpenWidth = 354;
    public const float TabWidth = 34;
    private const float Margin = 10;
    private const float Pad = 10;
    private const float TitleHeight = 30;
    private const float SortHeight = 36;
    private const float MoodHeight = 30;
    private const float HeaderHeight = TitleHeight + SortHeight + MoodHeight;
    private const float BottomPad = 12;
    private const float ScrollWidth = 12;
    private const float SortStep = (OpenWidth - (2 * Pad) + 4) / 3;
    private const int FontSize = Ui.ProseSize;
    private const int PixelSize = 16;
    private const ulong RefreshMs = 500;

    private readonly PresentationConfig _presentation;
    private readonly LawsConfig _laws;
    private readonly List<VillagerBoardRow> _rows = new();
    private readonly List<VillagerBoardRowView> _pool = new();
    private readonly Button[] _sortButtons = new Button[3];
    private readonly VScrollBar _scroll;
    private readonly StyleBox _panel = UiTheme.Box("panel", "PanelContainer");
    private readonly StyleBox _barBack = UiTheme.Box("background", "ProgressBar");
    private readonly Texture2D _open = UiTheme.Icon("close_left", UiTheme.Fold);
    private readonly Texture2D _closed = UiTheme.Icon("closed", UiTheme.Fold);
    private readonly Font _prose = UiTheme.ProseFont;
    private readonly Font _pixel = UiTheme.PixelFont;
    private readonly string _title;
    private HappinessSummary _summary;
    private VillagerSort _sort = VillagerSort.MostLawsBroken;
    private ulong _lastQueryMs;
    private bool _dirty = true;
    private int? _selectedId;
    private bool _expanded;
    private float _bottomInset = Margin;

    public VillagerBoardPanel(PresentationConfig presentation, LawsConfig laws)
    {
        _presentation = presentation;
        _laws = laws;
        _title = $"VILLAGERS ({KeyBindings.Name(KeyBindings.Board)})";
        MouseFilter = MouseFilterEnum.Stop;
        ClipContents = true;
        AnchorLeft = 0;
        AnchorRight = 0;
        AnchorTop = 0;
        AnchorBottom = 1;
        TooltipText = $"Villager board ({KeyBindings.Name(KeyBindings.Board)})";

        var group = new ButtonGroup();
        (string Label, VillagerSort Sort, string Tip)[] sorts =
        [
            ("Laws", VillagerSort.MostLawsBroken, "Most laws broken first, then the most recent"),
            ("Unhappy", VillagerSort.LeastHappy, "Unhappiest first"),
            ("Age", VillagerSort.Oldest, "Oldest first"),
        ];
        for (var i = 0; i < sorts.Length; i++)
        {
            var sort = sorts[i].Sort;
            var button = new Button
            {
                Text = sorts[i].Label, TooltipText = sorts[i].Tip, ToggleMode = true, ButtonGroup = group,
                FocusMode = FocusModeEnum.None, ButtonPressed = i == 0,
                Position = new Vector2(Pad + (i * SortStep), TitleHeight), Size = new Vector2(SortStep - 4, SortHeight - 4),
            };
            button.Pressed += () => SetSort(sort);
            _sortButtons[i] = button;
            AddChild(button);
        }

        _scroll = new VScrollBar { Step = 1, MouseFilter = MouseFilterEnum.Stop };
        _scroll.ValueChanged += _ => Rebind();
        AddChild(_scroll);
        Relayout();
    }

    /// <summary>Raised with the villager id when a row is clicked.</summary>
    public event Action<int>? VillagerChosen;

    /// <summary>The board was opened (true) or closed – by its key or its title bar.</summary>
    public event Action<bool>? ExpandedChanged;

    public bool Expanded
    {
        get => _expanded;
        set
        {
            if (_expanded != value)
            {
                _expanded = value;
                _dirty = true;
                Relayout();
                ExpandedChanged?.Invoke(value);
            }
        }
    }

    /// <summary>Villagers currently listed (after the last refresh).</summary>
    public int RowCount => _rows.Count;

    /// <summary>Id of the villager in the first visible row, if any (the smoke test clicks it).</summary>
    public int? TopRowId => _pool.Count > 0 ? _pool[0].VillagerId : null;

    /// <summary>The first row and the scroll bar, for the smoke test's checks on what fits.</summary>
    public (VillagerBoardRowView? Row, Rect2 Scroll) Layout => (_pool.Count > 0 ? _pool[0] : null, _scroll.GetRect());

    /// <summary>Activates the first visible row as a click would (see <see cref="VillagerBoardRowView.Activate"/>).</summary>
    public void ActivateTopRow()
    {
        if (_pool.Count > 0)
        {
            _pool[0].Activate();
        }
    }

    /// <summary>Space to keep free below the board (the legend lives there).</summary>
    public void SetBottomInset(float inset)
    {
        if (Math.Abs(_bottomInset - inset) > 0.5f)
        {
            _bottomInset = inset;
            Relayout();
        }
    }

    /// <summary>Call every frame; re-queries Core at most every <see cref="RefreshMs"/> ms (or at once after a change).</summary>
    public void Refresh(Simulation sim, int? selectedId)
    {
        if (!_expanded)
        {
            return;
        }

        var selectionChanged = selectedId != _selectedId;
        _selectedId = selectedId;
        var now = Time.GetTicksMsec();
        if (_dirty || now - _lastQueryMs >= RefreshMs)
        {
            _dirty = false;
            _lastQueryMs = now;
            VillagerBoard.Fill(_rows, sim.Context, _sort);
            _summary = VillagerBoard.Summary(sim.State, _presentation);
            Rebind();
            QueueRedraw();
        }
        else if (selectionChanged)
        {
            Rebind();
        }
    }

    /// <summary>Forget the old town's rows (new world).</summary>
    public void Clear()
    {
        _rows.Clear();
        _summary = default;
        _dirty = true;
        _scroll.Value = 0;
        Rebind();
        QueueRedraw();
    }

    public override void _GuiInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click when !_expanded || click.Position.Y <= TitleHeight:
                Expanded = !Expanded;
                AcceptEvent();
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown, Pressed: true } wheel when _expanded:
                _scroll.Value += wheel.ButtonIndex == MouseButton.WheelUp ? -3 : 3;
                AcceptEvent();
                break;
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized)
        {
            Rebind();
        }
    }

    public override void _Draw()
    {
        DrawStyleBox(_panel, new Rect2(Vector2.Zero, Size));
        if (!_expanded)
        {
            DrawString(_pixel, new Vector2(Mathf.Round((TabWidth - _pixel.GetStringSize(KeyBindings.Name(KeyBindings.Board), HorizontalAlignment.Left, -1, PixelSize).X) / 2) + 1, 24),
                KeyBindings.Name(KeyBindings.Board), HorizontalAlignment.Left, -1, PixelSize, Palette.Ambiguous);
            DrawTexture(_closed, new Vector2(Mathf.Round((TabWidth - _closed.GetWidth()) / 2), 32));
            return;
        }

        DrawString(_pixel, new Vector2(Pad, 22), _title, HorizontalAlignment.Left, -1, PixelSize, Palette.Ambiguous);
        DrawTexture(_open, new Vector2(Size.X - Pad - _open.GetWidth(), 9));

        // Mood at a glance: a three-colour bar in a Pixel UI frame, and the counts.
        var y = TitleHeight + SortHeight;
        var total = Math.Max(1, _summary.Total);
        var frame = new Rect2(Pad, y, Size.X - (2 * Pad), 10);
        DrawStyleBox(_barBack, frame);
        var inner = frame.Grow(-3);
        var x = inner.Position.X;
        x = MoodSegment(x, inner, inner.Size.X * _summary.Happy / total, Palette.Good);
        x = MoodSegment(x, inner, inner.Size.X * _summary.Ok / total, Palette.Ambiguous);
        MoodSegment(x, inner, inner.Size.X * _summary.Unhappy / total, Palette.Warning);

        DrawString(_prose, new Vector2(Pad, y + 27), MoodText, HorizontalAlignment.Left, -1, FontSize, Palette.Text);
    }

    /// <summary>The mood line under the bar (the smoke test checks it fits the board).</summary>
    public string MoodText => $"{_summary.Happy} happy · {_summary.Ok} OK · {_summary.Unhappy} unhappy";

    /// <summary>Width the mood line needs, in the font it is drawn in.</summary>
    public float MoodTextWidth => _prose.GetStringSize(MoodText, HorizontalAlignment.Left, -1, FontSize).X;

    /// <summary>Room for the mood line.</summary>
    public static float MoodTextRoom => OpenWidth - (2 * Pad);

    private float MoodSegment(float x, Rect2 inner, float width, Color colour)
    {
        DrawRect(new Rect2(x, inner.Position.Y, width, inner.Size.Y), colour);
        return x + width;
    }

    private void SetSort(VillagerSort sort)
    {
        if (_sort != sort)
        {
            _sort = sort;
            _dirty = true;
            _scroll.Value = 0;
        }
    }

    private void Relayout()
    {
        var width = _expanded ? OpenWidth : TabWidth;
        OffsetLeft = Margin;
        OffsetRight = Margin + width;
        OffsetTop = Hud.TopBarHeight + Margin;
        if (!_expanded)
        {
            // A short tab, not a full-height strip.
            AnchorBottom = 0;
            OffsetBottom = OffsetTop + 54;
        }
        else
        {
            AnchorBottom = 1;
            OffsetBottom = -_bottomInset;
        }

        foreach (var b in _sortButtons)
        {
            b.Visible = _expanded;
        }

        _scroll.Visible = _expanded;
        Rebind();
        QueueRedraw();
    }

    /// <summary>Points the pooled rows at the villagers scrolled into view; grows the pool only when it is too small.</summary>
    private void Rebind()
    {
        var listHeight = Math.Max(0, Size.Y - HeaderHeight - BottomPad);
        var visible = _expanded ? (int)(listHeight / VillagerBoardRowView.Height) : 0;
        while (_pool.Count < visible)
        {
            var row = new VillagerBoardRowView(id => VillagerChosen?.Invoke(id), _presentation.BoardHappyAtLeast, _presentation.BoardUnhappyBelow, _laws);
            _pool.Add(row);
            AddChild(row);
        }

        _scroll.Position = new Vector2(Size.X - ScrollWidth - 6, HeaderHeight);
        _scroll.Size = new Vector2(ScrollWidth, listHeight);
        _scroll.MaxValue = Math.Max(_rows.Count, 1);
        _scroll.Page = Math.Max(visible, 1);
        var first = (int)Math.Clamp(_scroll.Value, 0, Math.Max(0, _rows.Count - visible));
        for (var i = 0; i < _pool.Count; i++)
        {
            var view = _pool[i];
            var index = first + i;
            if (i < visible && index < _rows.Count)
            {
                view.Position = new Vector2(6, HeaderHeight + (i * VillagerBoardRowView.Height));
                view.Size = new Vector2(Size.X - ScrollWidth - 16, VillagerBoardRowView.Height);
                var row = _rows[index];
                view.Bind(row, row.Id == _selectedId);
            }
            else
            {
                view.Unbind();
            }
        }
    }
}
