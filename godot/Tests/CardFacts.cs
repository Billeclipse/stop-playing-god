using Spg.Core.Config;
using Spg.Core.Demands;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Text;

namespace StopPlayingGod.Tests;

/// <summary>
/// Opens a card of every kind at its worst – all laws on, the longest names – and checks that every fact that decides it
/// can be read in the inspector without scrolling: a fact below the fold makes a fair card a guess. Part of the smoke test.
/// </summary>
public sealed class CardFacts
{
    private readonly Main _main;
    private readonly List<(string Name, Demand? Card, string[] Facts)> _cases = [];
    private readonly List<LawId> _lawsBefore;
    private readonly List<Demand> _openBefore;
    private readonly Villager _stranger = new() { Stage = LifeStage.Adult };
    private int _breaker;
    private int _case = -1;
    private int _frames;

    public CardFacts(Main main)
    {
        _main = main;
        var state = main.Sim.State;
        _lawsBefore = [.. state.ActiveLaws];
        _openBefore = [.. state.Demands.Open];
        state.ActiveLaws.Clear();
        state.ActiveLaws.AddRange(main.Sim.Config.Laws.Definitions.Select(d => d.Id).Order());
        ShowLawLines();
        AddCases();
    }

    /// <summary>The HUD fills these in each tick; this check runs paused, so it shows and hides them itself.</summary>
    private void ShowLawLines()
    {
        foreach (var law in _main.Sim.Config.Laws.Definitions)
        {
            var line = _main.Hud.LawLineOf(law.Id);
            line.Text = Hud.LawLine(law.Benefit, 12, 74);
            line.Visible = _main.Sim.State.IsLawActive(law.Id);
        }
    }

    /// <summary>What was checked, for the log.</summary>
    public string Summary => $"all laws on, 1280×720: the deciding facts of {_cases.Count} cases show without scrolling ({string.Join(", ", _cases.Select(c => c.Name))})";

    /// <summary>One frame further. True when every card has been checked and the town is as it was.</summary>
    public bool Step()
    {
        var open = _main.Sim.State.Demands.Open;
        if (_case >= 0 && ++_frames < 3)
        {
            return false; // the label wraps and the panel lays out on the next frames
        }

        if (_case >= 0)
        {
            Check(_cases[_case]);
        }

        open.Clear();
        if (++_case == _cases.Count)
        {
            open.AddRange(_openBefore);
            _main.Sim.Context.RemoveVillager(_stranger);
            _main.Sim.State.ActiveLaws.Clear();
            _main.Sim.State.ActiveLaws.AddRange(_lawsBefore);
            ShowLawLines();
            return true;
        }

        if (_cases[_case].Card is { } card)
        {
            open.Add(card);
        }

        _main.SelectVillager(_cases[_case].Card?.SubjectId ?? _breaker);
        _frames = 0;
        return false;
    }

    private void Check((string Name, Demand? Card, string[] Facts) c)
    {
        foreach (var fact in c.Facts)
        {
            if (!_main.Hud.InspectorShows(fact))
            {
                throw new InvalidOperationException($"{c.Name}: \"{fact}\" cannot be read in the inspector without scrolling:\n{_main.Hud.InspectorText}");
            }
        }

        // Under the name stands what they prayed with, then who they are: no live fact in between that says otherwise.
        if (c.Card is Petition prayer && _main.Hud.InspectorText.Split('\n') is var lines
            && (lines[1] != c.Facts[0] || !lines[2].StartsWith(_main.Sim.Context.FindVillager(prayer.VillagerId)!.Sex.ToString(), StringComparison.Ordinal)))
        {
            throw new InvalidOperationException($"{c.Name}: the facts they prayed with must stand alone under the name:\n{_main.Hud.InspectorText}");
        }
    }

    private void AddCases()
    {
        var sim = _main.Sim;
        var laws = sim.Config.Laws.Definitions;
        var names = sim.Config.Names;
        var a = sim.State.Villagers.OrderByDescending(v => v.FullName.Length).First();
        var b = _stranger; // the small town may be one family, and close kin can't feud
        b.Id = sim.State.NextVillagerId;
        b.Name = names.Female.Concat(names.Male).MaxBy(n => n.Length)!;
        b.FamilyName = names.Family.MaxBy(n => n.Length)!;
        sim.Context.AddVillager(b);
        var law = laws.OrderByDescending(d => d.Name.Length).First();
        a.LawsBroken = 88;
        a.LastLawBroken = law.Id;
        a.LastLawBrokenTick = sim.State.Tick;
        a.LastBreakHunger = 88;
        a.RecentBreakTicks.Add(sim.State.Tick);
        _breaker = a.Id;
        b.Ties.Add(new Tie(a.Id, TieKind.Grudge, 1, sim.State.Tick, TieCause.HeardOfTheft));

        // A prayer's facts as they were when they prayed; the live ones (88 breaks, this home) may say the opposite.
        Add("house prayer", new Petition { Kind = PetitionKind.House, VillagerId = a.Id, Detail = "88 live in their house for 88." }, "When they prayed: 88 live in their house for 88.");
        Add("food prayer", new Petition { Kind = PetitionKind.Food, VillagerId = a.Id, Detail = "Hunger 100 of 100." }, "When they prayed: Hunger 100 of 100.");
        foreach (var texts in (PetitionTextsConfig[])[sim.Config.Demands.Prayer.Repeal.Need, sim.Config.Demands.Prayer.Repeal.Whim])
        {
            var detail = texts.Detail.Replace("{happiness}", "100", StringComparison.Ordinal);
            Add("repeal prayer", new Petition { Kind = PetitionKind.Repeal, VillagerId = a.Id, Law = law.Id, Detail = detail }, "When they prayed: " + detail);
        }

        // A trial's own facts, not what the accused did since: here their last break was made hungry, the case's was not (B01).
        var caseFacts = $"When accused: 77 breaks this year (last: {law.Name}), not hungry";
        var grudge = new CrossedGrudge(b.Id, b.FullName, a.Id, a.FullName, sim.State.Tick, TieCause.HeardOfTheft, HolderInA: false);
        Add("trial", new Trial { CulpritId = a.Id, Law = law.Id, BreaksAtRaise = 77, LastLaw = law.Id, MadeHungry = false }, caseFacts);
        Add("accused trial", new Trial { CulpritId = a.Id, AccuserId = b.Id, Grudge = grudge, Law = NoStealingLaw.Key, BreaksAtRaise = 77, LastLaw = law.Id, MadeHungry = false }, caseFacts, "(grudge: heard they steal, year ");
        Add("first charge", new Trial { CulpritId = a.Id, Law = law.Id }, "When accused: 0 breaks this year\n");
        Add("confession", new Confession { ConfessorId = a.Id, MadeHungry = true, BreaksAtRaise = 88 }, "88 this year", "made hungry");
        Add("ringleader", new Ringleader { LeaderId = a.Id }, "Laws broken: 88×", "Stirred up: ", "(their obedience: ");
        Add("prophet", new Prophecy { ProphetId = a.Id, Law = law.Id, Forbids = true, IsTrue = false }, $"When they spoke, {law.Name} was not law", "this year");
        Add("feud", new Feud
        {
            AId = a.Id, BId = b.Id, AName = $"the {Surnames.Plural(a.FamilyName)}", BName = $"the {Surnames.Plural(b.FamilyName)}",
            Grudges = [grudge],
        }, "First, year ", $"against {a.FullName} (heard they steal)");
        _cases.Add(("no card, before a smite", null, [$"· {DemandFacts.BreaksThisYear(sim.Context, a)} this year"]));

        void Add(string name, Demand card, params string[] facts)
        {
            card.Id = 9100 + _cases.Count;
            card.RaisedTick = sim.State.Tick;
            card.ExpiresTick = sim.State.Tick + 100;
            card.Title = card.Speech = name;
            card.Options = [new DemandOption("none", string.Empty, 0, IsDefault: true, Choosable: false)];
            _cases.Add((name, card, facts));
        }
    }
}
