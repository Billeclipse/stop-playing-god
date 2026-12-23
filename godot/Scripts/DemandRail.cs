using Godot;
using Spg.Core;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// The demand rail (docs/design-v0.2.md §2.6): three fixed slots along the bottom of the screen, left of the side
/// panel. The map ends above it, so a card never covers anything on the map. Each card states only the claim – who asks
/// or is accused of what, in their own words – with a countdown in real seconds at the current speed, one button per
/// option the card offers, and Find for the villager it is about. The deciding facts are not here (§2.5): they are in
/// the inspector and on the HUD. A card keeps its slot while open; an empty slot stays as a faint frame. Built once and
/// re-bound to whatever Core has open; nothing here decides what an answer does or whether it was right.
/// </summary>
public sealed partial class DemandRail : Control
{
    /// <summary>Height of the rail at the base 1280×720 canvas.</summary>
    public const float Height = 140;

    public const int Slots = 3;

    /// <summary>The most option buttons a card has (all kinds but prayers offer three).</summary>
    public const int MaxOptions = 3;

    private const float Gap = 4;

    private readonly Card[] _cards = new Card[Slots];
    private double _ticksPerSecondAt1x = 7;
    private int _hoveredSlot = -1;
    private int _hoveredDemand = -1;

    public DemandRail()
    {
        Name = "DemandRail";
        MouseFilter = MouseFilterEnum.Stop;
        AnchorLeft = 0;
        AnchorRight = 1;
        AnchorTop = 1;
        AnchorBottom = 1;
        OffsetLeft = 0;
        OffsetRight = -Hud.SidePanelWidth;
        OffsetTop = -Height;
        OffsetBottom = 0;

        var back = new Panel { MouseFilter = MouseFilterEnum.Ignore };
        back.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(back);
        for (var i = 0; i < Slots; i++)
        {
            var card = new Card();
            card.Find.Pressed += () =>
            {
                FindPressed?.Invoke(card.DemandId);
                SubjectChosen?.Invoke(card.SubjectId);
            };
            for (var j = 0; j < MaxOptions; j++)
            {
                var button = card.Options[j];
                var index = j;
                button.Pressed += () => AnswerRequested?.Invoke(card.DemandId, card.OptionIds[index]);
            }

            _cards[i] = card;
            AddChild(card.Root);
        }
    }

    /// <summary>The god pressed an option button: (demand id, option id).</summary>
    public event Action<int, string>? AnswerRequested;

    /// <summary>The god pressed Find: show the villager the card is about.</summary>
    public event Action<int>? SubjectChosen;

    /// <summary>A card's Find was pressed (demand id) – for the playtest log.</summary>
    public event Action<int>? FindPressed;

    /// <summary>A demand got a slot, i.e. its card is now on screen: (demand id, slot).</summary>
    public event Action<int, int>? CardShown;

    /// <summary>The mouse moved onto a card (demand id); raised when the card under the mouse changes, not every frame.</summary>
    public event Action<int>? CardHovered;

    /// <summary>How many slots show a card (the smoke test reads it).</summary>
    public int VisibleCards => _cards.Count(c => c.DemandId >= 0);

    public Rect2 RailRect => GetGlobalRect();

    public Rect2 CardRect(int slot) => _cards[slot].Root.GetGlobalRect();

    public int CardDemandId(int slot) => _cards[slot].DemandId;

    public string CardTitle(int slot) => _cards[slot].Title.Text;

    /// <summary>Every label on the card, top to bottom (the smoke test checks none of it states a deciding fact).</summary>
    public string CardText(int slot) => $"{_cards[slot].Title.Text}\n{_cards[slot].Speech.Text}";

    /// <summary>The slot showing this demand, or -1 (a plain loop: it runs every frame).</summary>
    public int SlotOf(int demandId)
    {
        for (var i = 0; i < Slots; i++)
        {
            if (_cards[i].DemandId == demandId)
            {
                return i;
            }
        }

        return -1;
    }

    public Rect2 OptionRect(int slot, string optionId) => _cards[slot].Options[OptionIndex(slot, optionId)].GetGlobalRect();

    public bool CanPress(int slot, string optionId) => !_cards[slot].Options[OptionIndex(slot, optionId)].Disabled;

    public Rect2 FindRect(int slot) => _cards[slot].Find.GetGlobalRect();

    public bool HasFind(int slot) => _cards[slot].Find.Visible;

    /// <summary>Presses an option button the way a click would.</summary>
    public void PressOption(int slot, string optionId) => _cards[slot].Options[OptionIndex(slot, optionId)].EmitSignal(BaseButton.SignalName.Pressed);

    public void PressFind(int slot) => _cards[slot].Find.EmitSignal(BaseButton.SignalName.Pressed);

    /// <summary>True when a card shows every word of its claim and speech and every button label in full.</summary>
    public bool CardShowsAllText(int slot)
    {
        var card = _cards[slot];
        foreach (var label in new[] { card.Title, card.Speech })
        {
            var needed = label.GetThemeFont("font").GetMultilineStringSize(
                label.Text, HorizontalAlignment.Left, label.Size.X, label.GetThemeFontSize("font_size"));
            if (needed.X > label.Size.X + 1 || needed.Y > label.Size.Y + 1)
            {
                return false;
            }
        }

        // The panel grows with its content, so its own rectangle proves nothing: the row must fit the slot.
        var root = card.Root.GetGlobalRect();
        if (root.Size.X > SlotWidth + 0.5f)
        {
            return false;
        }

        foreach (var button in card.Options.Append(card.Find))
        {
            if (button.Visible && !root.Encloses(button.GetGlobalRect()))
            {
                return false;
            }
        }

        return root.End.Y <= GetGlobalRect().End.Y + 0.5f;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized)
        {
            Layout();
        }
    }

    /// <summary>
    /// Shows Core's open demands. Called every frame: a card is re-bound only when its slot gets another demand, and
    /// the countdown text only changes when the whole second does. While time stands still the option buttons are off –
    /// pause is for looking, not answering (Core would refuse the answer anyway).
    /// </summary>
    public void Refresh(Simulation sim, double speed)
    {
        var state = sim.State;
        _ticksPerSecondAt1x = sim.Config.Targets.TicksPerSecondAt1x;
        var showing = !state.RunEnded && !state.TownLost;
        var open = state.Demands.Open;

        // Cards whose demand has closed leave their slot; the others stay where they are.
        foreach (var card in _cards)
        {
            if (card.DemandId >= 0 && (!showing || state.Demands.Find<Demand>(card.DemandId) is null))
            {
                card.Clear();
            }
        }

        if (showing)
        {
            foreach (var demand in open)
            {
                if (SlotOf(demand.Id) >= 0)
                {
                    continue;
                }

                var free = SlotOf(-1);
                if (free < 0)
                {
                    break;
                }

                _cards[free].Bind(demand);
                CardShown?.Invoke(demand.Id, free);
            }
        }

        TrackHover();

        var paused = speed <= 0;
        foreach (var card in _cards)
        {
            if (card.DemandId < 0 || state.Demands.Find<Demand>(card.DemandId) is not { } demand)
            {
                continue;
            }

            var left = Math.Max(0, demand.ExpiresTick - state.Tick);
            if (Math.Abs(card.Wait.Value - left) > 0.5)
            {
                card.Wait.Value = left;
            }

            card.ShowSeconds(paused ? -1 : (int)Math.Ceiling(left / (_ticksPerSecondAt1x * speed)));
            for (var j = 0; j < MaxOptions; j++)
            {
                var button = card.Options[j];
                if (!button.Visible)
                {
                    continue;
                }

                var poor = state.DivinePower + 1e-9 < card.OptionCosts[j];
                var disabled = paused || poor;
                if (button.Disabled != disabled)
                {
                    button.Disabled = disabled;
                }

                var tooltip = paused ? Simulation.TimeStandsStill : poor ? $"Needs {card.OptionCosts[j]:0} Divine Power." : card.OptionTooltips[j];
                if (button.TooltipText != tooltip)
                {
                    button.TooltipText = tooltip;
                }
            }
        }
    }

    /// <summary>Which card the mouse is on; tells <see cref="CardHovered"/> only when that changes (no allocation).</summary>
    private void TrackHover()
    {
        var mouse = GetGlobalMousePosition();
        var slot = -1;
        for (var i = 0; i < Slots; i++)
        {
            if (_cards[i].DemandId >= 0 && _cards[i].Root.GetGlobalRect().HasPoint(mouse))
            {
                slot = i;
                break;
            }
        }

        var demand = slot < 0 ? -1 : _cards[slot].DemandId;
        if (slot == _hoveredSlot && demand == _hoveredDemand)
        {
            return;
        }

        _hoveredSlot = slot;
        _hoveredDemand = demand;
        if (demand >= 0)
        {
            CardHovered?.Invoke(demand);
        }
    }

    private int OptionIndex(int slot, string optionId)
    {
        var index = Array.IndexOf(_cards[slot].OptionIds, optionId);
        return index >= 0 ? index : throw new InvalidOperationException($"slot {slot} has no '{optionId}' button");
    }

    private float SlotWidth => (Size.X - (Gap * (Slots + 1))) / Slots;

    private void Layout()
    {
        var width = SlotWidth;
        for (var i = 0; i < Slots; i++)
        {
            var root = _cards[i].Root;
            root.Position = new Vector2(Gap + (i * (width + Gap)), Gap);
            root.CustomMinimumSize = new Vector2(width, Height - (2 * Gap)); // first: the old, wider minimum would keep the card wide
            root.Size = root.CustomMinimumSize;
        }
    }

    /// <summary>One reusable card in a fixed slot.</summary>
    private sealed class Card
    {
        private readonly VBoxContainer _content;
        private int _seconds = int.MinValue;

        public Card()
        {
            Root = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, ClipContents = true, ThemeTypeVariation = UiTheme.CardEmpty };
            _content = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
            _content.AddThemeConstantOverride("separation", 1);
            Root.AddChild(_content);

            Title = Line(Palette.Ambiguous);
            Speech = Line(Palette.Text);
            _content.AddChild(Title);
            _content.AddChild(Speech);

            // The countdown row is only as tall as its bar: the seconds label sits in a bar-high holder and its line's
            // empty top and bottom padding overhangs into the gaps, so four lines of 14 px text fit the 140 px rail.
            var timeRow = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            timeRow.AddThemeConstantOverride("separation", 6);
            Wait = Ui.Bar();
            Wait.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            Wait.CustomMinimumSize = new Vector2(60, 12);
            Wait.MouseFilter = MouseFilterEnum.Ignore;
            timeRow.AddChild(Wait);
            var holder = new Control { CustomMinimumSize = new Vector2(52, 12), MouseFilter = MouseFilterEnum.Ignore };
            Seconds = Ui.Label(string.Empty, Ui.ProseSize, Palette.TextDim);
            Seconds.SetAnchorsPreset(LayoutPreset.FullRect);
            Seconds.GrowVertical = GrowDirection.Both;
            Seconds.HorizontalAlignment = HorizontalAlignment.Right;
            Seconds.VerticalAlignment = VerticalAlignment.Center;
            holder.AddChild(Seconds);
            timeRow.AddChild(holder);
            _content.AddChild(timeRow);

            var buttons = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            buttons.AddThemeConstantOverride("separation", 4);
            for (var j = 0; j < MaxOptions; j++)
            {
                Options[j] = new Button { FocusMode = FocusModeEnum.None, Visible = false, ThemeTypeVariation = UiTheme.CardButton };
                buttons.AddChild(Options[j]);
            }

            var spacer = new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
            buttons.AddChild(spacer);
            Find = new Button { Text = "Find", FocusMode = FocusModeEnum.None, ThemeTypeVariation = UiTheme.CardButton, TooltipText = "Show who this is about – the inspector holds the facts." };
            buttons.AddChild(Find);
            _content.AddChild(buttons);
        }

        public PanelContainer Root { get; }

        public Label Title { get; }

        public Label Speech { get; }

        public ProgressBar Wait { get; }

        public Label Seconds { get; }

        public Button[] Options { get; } = new Button[MaxOptions];

        public string[] OptionIds { get; } = new string[MaxOptions];

        public double[] OptionCosts { get; } = new double[MaxOptions];

        public string[] OptionTooltips { get; } = new string[MaxOptions];

        public Button Find { get; }

        public int DemandId { get; private set; } = -1;

        public int SubjectId { get; private set; } = -1;

        public void Bind(Demand demand)
        {
            DemandId = demand.Id;
            SubjectId = demand.SubjectId ?? -1;
            Title.Text = demand.Title;
            Speech.Text = demand is Trial { Plea: { Length: > 0 } plea } ? plea : $"“{demand.Speech}”";
            Wait.MaxValue = Math.Max(1, demand.ExpiresTick - demand.RaisedTick);
            var j = 0;
            foreach (var option in demand.Options)
            {
                if (!option.Choosable || j >= MaxOptions)
                {
                    continue;
                }

                OptionIds[j] = option.Id;
                OptionCosts[j] = option.Cost;
                OptionTooltips[j] = option.IsDefault ? "What the town will do anyway if you say nothing."
                    : demand is Feud ? "If you say nothing, they fight it out." : string.Empty;
                Options[j].Text = option.Cost > 0 ? $"{option.Label} ({option.Cost:0})" : option.Label;
                Options[j].Visible = true;
                j++;
            }

            for (; j < MaxOptions; j++)
            {
                Options[j].Visible = false;
                OptionIds[j] = string.Empty;
            }

            Find.Visible = demand.SubjectId is not null;
            _seconds = int.MinValue;
            _content.Visible = true;
            Root.ThemeTypeVariation = UiTheme.CardPanel;
        }

        public void Clear()
        {
            DemandId = -1;
            SubjectId = -1;
            _content.Visible = false;
            Root.ThemeTypeVariation = UiTheme.CardEmpty;
        }

        /// <summary>Real seconds left at the current speed; negative while time stands still.</summary>
        public void ShowSeconds(int seconds)
        {
            if (seconds == _seconds)
            {
                return;
            }

            _seconds = seconds;
            Seconds.Text = seconds < 0 ? "paused" : $"{seconds} s";
        }

        /// <summary>Wraps inside the card's fixed width: a long name makes the text wrap, never the card wider.</summary>
        private static Label Line(Color colour)
        {
            var label = Ui.Label(string.Empty, Ui.ProseSize, colour);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.AddThemeConstantOverride("line_spacing", 0); // 14 px prose in a 140 px rail: lines sit close
            label.MouseFilter = MouseFilterEnum.Ignore;
            return label;
        }
    }
}
