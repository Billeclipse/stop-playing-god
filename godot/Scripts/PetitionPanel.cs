using Godot;
using Spg.Core;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// The open prayers, as cards at the top right of the map: who asks, what they say, the facts the god can check,
/// how long they will wait, a Find button (show me who prays) and a Grant button. Letting the bar run out is the
/// refusal. A card lies over the town, so only its two buttons take the mouse: every other click, hover or wheel
/// turn on it goes to the map underneath. The cards are built once and re-bound to whatever Core has open; nothing
/// here decides what a prayer is or does, and whether it was a real need is never shown.
/// </summary>
public sealed partial class PetitionPanel : VBoxContainer
{
    public const float CardWidth = 264;

    private readonly Card[] _cards;

    /// <param name="cards">The most prayers Core can have open at once (<c>PetitionsConfig.MaxOpenAtOnce</c>).</param>
    public PetitionPanel(int cards)
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 6);
        _cards = new Card[cards];
        for (var i = 0; i < cards; i++)
        {
            var card = new Card();
            card.Grant.Pressed += () => GrantRequested?.Invoke(card.PetitionId);
            card.Find.Pressed += () => PetitionerChosen?.Invoke(card.VillagerId);
            _cards[i] = card;
            AddChild(card.Root);
        }
    }

    /// <summary>The god pressed Grant on the prayer with this id.</summary>
    public event Action<int>? GrantRequested;

    /// <summary>The god pressed Find on a card: show the villager who prays.</summary>
    public event Action<int>? PetitionerChosen;

    /// <summary>How many cards are showing (the smoke test reads it).</summary>
    public int VisibleCards
    {
        get
        {
            var count = 0;
            foreach (var card in _cards)
            {
                count += card.Root.Visible ? 1 : 0;
            }

            return count;
        }
    }

    public Rect2 CardRect(int index) => _cards[index].Root.GetGlobalRect();

    public string CardTitle(int index) => _cards[index].Title.Text;

    public int CardPetitionId(int index) => _cards[index].PetitionId;

    public bool CanGrant(int index) => !_cards[index].Grant.Disabled;

    public Rect2 GrantRect(int index) => _cards[index].Grant.GetGlobalRect();

    public Rect2 FindRect(int index) => _cards[index].Find.GetGlobalRect();

    /// <summary>
    /// True when a card shows every word of its title, speech and fact line (the smoke test checks the longest law
    /// name): the fact line is how the god tells a need from a whim, so none of it may be cut off.
    /// </summary>
    public bool CardShowsAllText(int index)
    {
        var card = _cards[index];
        foreach (var label in card.Lines)
        {
            var needed = label.GetThemeFont("font").GetMultilineStringSize(
                label.Text, HorizontalAlignment.Left, label.Size.X, label.GetThemeFontSize("font_size"));
            if (needed.X > label.Size.X + 1 || needed.Y > label.Size.Y + 1)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Presses a card's Grant button the way a click would.</summary>
    public void PressGrant(int index) => _cards[index].Grant.EmitSignal(BaseButton.SignalName.Pressed);

    /// <summary>Presses a card's Find button the way a click would.</summary>
    public void PressFind(int index) => _cards[index].Find.EmitSignal(BaseButton.SignalName.Pressed);

    /// <summary>
    /// True if <paramref name="screenPoint"/> is on a button of a visible card – the only parts of a card that keep
    /// a click from the map. The rest of the card covers houses and people the god must still be able to pick.
    /// </summary>
    public bool TakesMouseAt(Vector2 screenPoint)
    {
        foreach (var card in _cards)
        {
            if (card.Root.Visible && (card.Grant.GetGlobalRect().HasPoint(screenPoint) || card.Find.GetGlobalRect().HasPoint(screenPoint)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Shows Core's open prayers. Called every frame: texts change only when a card gets another prayer.</summary>
    public void Refresh(Simulation sim)
    {
        var state = sim.State;
        var open = state.Demands.Open;
        var showing = !state.RunEnded && !state.TownLost;
        var next = 0;
        for (var i = 0; i < _cards.Length; i++)
        {
            var card = _cards[i];
            Petition? prayer = null;
            while (showing && prayer is null && next < open.Count)
            {
                prayer = open[next++] as Petition;
            }

            if (prayer is null)
            {
                if (card.Root.Visible)
                {
                    card.Root.Visible = false;
                    card.PetitionId = -1;
                }

                continue;
            }

            if (card.PetitionId != prayer.Id)
            {
                card.Bind(prayer);
            }

            var left = Math.Max(0, prayer.ExpiresTick - state.Tick);
            if (Math.Abs(card.Wait.Value - left) > 0.5)
            {
                card.Wait.Value = left;
            }

            var cannot = state.DivinePower < prayer.Cost;
            if (card.Grant.Disabled != cannot)
            {
                card.Grant.Disabled = cannot;
            }
        }
    }

    /// <summary>One reusable card.</summary>
    private sealed class Card
    {
        public Card()
        {
            Root = Ui.Panel(Palette.PrayerCard, margin: 6);
            Root.CustomMinimumSize = new Vector2(CardWidth, 0);

            // The card itself never takes the mouse (so it has no tooltip either): only Find and Grant do.
            Root.MouseFilter = MouseFilterEnum.Ignore;
            Root.Visible = false;
            var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            col.AddThemeConstantOverride("separation", 2);
            Root.AddChild(col);

            Title = Line(13, Palette.Ambiguous);
            Speech = Line(12, Colors.White);
            Detail = Line(12, Palette.TextDim);
            col.AddChild(Title);
            col.AddChild(Speech);
            col.AddChild(Detail);
            Lines = [Title, Speech, Detail];

            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            row.AddThemeConstantOverride("separation", 8);
            Wait = Ui.Bar(Palette.Ambiguous);
            Wait.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            Wait.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            Wait.CustomMinimumSize = new Vector2(60, 8);
            Wait.MouseFilter = MouseFilterEnum.Ignore;
            row.AddChild(Wait);
            Find = new Button { Text = "Find", FocusMode = FocusModeEnum.None, TooltipText = "Show who prays – they carry a light." };
            row.AddChild(Find);
            Grant = new Button { Text = "Grant", FocusMode = FocusModeEnum.None, TooltipText = "Answer this prayer – or let the bar run out." };
            row.AddChild(Grant);
            Ui.Face(Find);
            Ui.Face(Grant);
            col.AddChild(row);
        }

        public PanelContainer Root { get; }

        public Label Title { get; }

        public Label Speech { get; }

        public Label Detail { get; }

        /// <summary>The three text lines, top to bottom.</summary>
        public Label[] Lines { get; }

        public ProgressBar Wait { get; }

        public Button Find { get; }

        public Button Grant { get; }

        public int PetitionId { get; set; } = -1;

        public int VillagerId { get; private set; }

        public void Bind(Petition prayer)
        {
            PetitionId = prayer.Id;
            VillagerId = prayer.VillagerId;
            Title.Text = prayer.Title;
            Speech.Text = $"“{prayer.Speech}”";
            Detail.Text = prayer.Detail;
            Grant.Text = prayer.Cost > 0 ? $"Grant ({prayer.Cost:0})" : "Grant";
            Wait.MaxValue = Math.Max(1, prayer.ExpiresTick - prayer.RaisedTick);
            Root.Visible = true;
        }

        /// <summary>
        /// Wraps inside the card's fixed width: a long name or law makes the card taller, never wider, and no word is
        /// cut off ("…lift Limit of Chil…" hid the very thing being asked).
        /// </summary>
        private static Label Line(int size, Color colour)
        {
            var label = Ui.Label(string.Empty, size, colour);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.MouseFilter = MouseFilterEnum.Ignore;
            return label;
        }
    }
}
