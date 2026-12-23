using Spg.Core.Commands;
using Spg.Core.Demands;
using Spg.Core.Events;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;
using Spg.SimRunner;

namespace Spg.Core.Tests.Systems;

/// <summary>
/// QA B01: whoever answers by the facts the inspector gives (the careful policy, which reads nothing else) is right at any
/// moment while the card is open, whatever its subject does meanwhile.
/// </summary>
public sealed class CardFactsTests
{
    /// <summary>
    /// Every case of every card kind whose subject can still break a law, except the repeal prayer: the inspector does not show what decides that one (D129).
    /// "right": the facts lead to the right answer (a prayer: to granting exactly a real need). "safe": the card has no right answer, the facts must not lead to a wrong one.
    /// </summary>
    public static TheoryData<string, string, long, double?> Moments()
    {
        (string Case, string Expected)[] cases =
        [
            ("trial, hungry", "right"), ("trial, well fed", "safe"), ("trial, well fed, repeated", "safe"),
            ("false charge", "right"), ("false charge, once broke a law hungry", "right"),
            ("confession, hungry", "right"), ("confession, first slip", "right"), ("confession, repeated", "safe"),
            ("feud", "right"), ("true prophecy", "right"), ("false prophecy", "right"),
            ("ringleader who broke no law", "safe"), ("ringleader who did", "safe"),
            ("food prayer, need", "right"), ("food prayer, whim", "right"), ("house prayer, need", "right"), ("house prayer, whim", "right"),
        ];
        var data = new TheoryData<string, string, long, double?>();
        foreach (var (name, expected) in cases)
        {
            foreach (var after in (long[])[1, 46, 140])
            {
                foreach (var breaksAgainAt in (double?[])[null, 20, 90])
                {
                    data.Add(name, expected, after, breaksAgainAt);
                }
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Moments))]
    public void TheFacts_LeadToTheRightAnswer_AtAnyMoment(string card, string expected, long after, double? breaksAgainAt)
    {
        foreach (var chaos in (double[])[10, 80])
        {
            var (sim, demand) = Open(card, chaos);
            var subject = sim.Context.FindVillager(demand.SubjectId)!;
            if (breaksAgainAt is { } hunger)
            {
                sim.State.Tick++;
                subject.Needs.Hunger = hunger;
                LawComplianceSystem.RecordBreak(sim.Context, subject, RestDayLaw.Key);
                LawComplianceSystem.RecordBreak(sim.Context, subject, RestDayLaw.Key);
                subject.Needs.Hunger = 20;
                sim.State.Tick--;
            }

            sim.State.Tick += after;
            if (demand is Petition prayer)
            {
                Assert.Equal(prayer.Deserved, DemandPolicies.LooksLikeNeed(sim, prayer));
                continue;
            }

            Assert.Equal(expected == "right", DemandPolicies.HasRightAnswer(sim, demand));
            DemandAnswered? answered = null;
            sim.Events.Subscribe<DemandAnswered>(e => answered = e);
            var option = DemandPolicies.Careful(sim, demand) ?? demand.Default.Id;
            Assert.True(new AnswerDemandCommand(demand.Id, option).Apply(sim.Context));
            if (expected == "right")
            {
                Assert.Equal(DemandJudgment.Right, answered!.Judgment);
            }
            else
            {
                Assert.NotEqual(DemandJudgment.Wrong, answered!.Judgment);
            }
        }
    }

    /// <summary>A town of two families with one card of that kind, raised by the rules themselves.</summary>
    private static (Simulation Sim, Demand Demand) Open(string card, double chaos)
    {
        var config = TestConfig.Default;
        var w = new TestWorld(config, new FixedRandom(card is "false prophecy" ? 0.99 : 0));
        w.State.Tick = w.Ctx.Clock.TicksPerYear * 10;
        w.State.DivinePower = 100;
        w.State.Chaos = chaos;
        w.State.ActiveLaws.AddRange(config.Laws.Definitions.Select(d => d.Id).Order());
        var home = w.AddHouse();
        var subject = w.AddVillager(homeId: home.Id, setup: v => v.MotherId = 900);
        var other = w.AddVillager(setup: v => v.MotherId = 901);
        void Break(int times, double hunger, long ago = 1)
        {
            w.State.Tick -= ago;
            subject.Needs.Hunger = hunger;
            for (var i = 0; i < times; i++)
            {
                LawComplianceSystem.RecordBreak(w.Ctx, subject, NoStealingLaw.Key);
            }

            subject.SeenTheft = new SeenTheft(w.State.Tick, other.Id, hunger);
            subject.Needs.Hunger = 20;
            w.State.Tick += ago;
        }

        Demand Raise(IDemandKind kind) => kind.Raise(w.Ctx) ?? throw new InvalidOperationException($"{card}: nothing was raised");
        Tie Grudge(Villager target) => new(target.Id, TieKind.Grudge, 1, w.State.Tick - 5, TieCause.Fight);
        void Lie()
        {
            var culprit = w.AddVillager(); // the town only sits in judgment when there is a real case too
            LawComplianceSystem.RecordBreak(w.Ctx, culprit, NoStealingLaw.Key);
            LawComplianceSystem.RecordBreak(w.Ctx, culprit, NoStealingLaw.Key);
            other.Ties.Add(Grudge(subject));
        }

        Demand demand;
        switch (card)
        {
            case "trial, hungry": Break(3, 90); demand = Raise(new TrialKind()); break;
            case "trial, well fed": Break(2, 20); demand = Raise(new TrialKind()); break;
            case "trial, well fed, repeated": Break(3, 20); demand = Raise(new TrialKind()); break;
            case "false charge": Lie(); demand = Raise(new TrialKind()); break;
            case "false charge, once broke a law hungry":
                Break(1, 90, ago: w.Ctx.Clock.TicksPerYear * 2);
                Lie();
                demand = Raise(new TrialKind());
                break;
            case "confession, hungry" or "confession, first slip" or "confession, repeated":
                subject.Traits.Faith = 0.9;
                Break(card is "confession, first slip" ? 1 : 3, card is "confession, hungry" ? 90 : 20);
                demand = Raise(new ConfessionKind());
                break;
            case "feud":
                subject.Ties.Add(Grudge(other));
                other.Ties.Add(Grudge(subject) with { SinceTick = 3 });
                demand = Raise(new FeudKind());
                break;
            case "true prophecy" or "false prophecy":
                w.State.ProphetId = subject.Id;
                demand = Raise(new ProphetKind());
                break;
            case "ringleader who broke no law" or "ringleader who did":
                subject.Traits.Obedience = 0.1;
                for (var i = 0; i < 3; i++)
                {
                    var friend = w.AddVillager(setup: v => v.DefiantUntilHour = long.MaxValue);
                    subject.Ties.Add(new Tie(friend.Id, TieKind.Friend, 1, 0, TieCause.Plaza));
                }

                if (card is "ringleader who did")
                {
                    Break(2, 20);
                }

                demand = Raise(new RingleaderKind());
                break;
            default:
                var crowded = card is "house prayer, need";
                for (var i = 0; i < (crowded ? home.Capacity : 1); i++)
                {
                    w.AddVillager(ageYears: 5, homeId: home.Id);
                }

                demand = new Petition
                {
                    Id = 1, VillagerId = subject.Id, RaisedTick = w.State.Tick, ExpiresTick = w.State.Tick + 180, Deserved = card.EndsWith("need", StringComparison.Ordinal),
                    Kind = card.StartsWith("food", StringComparison.Ordinal) ? PetitionKind.Food : PetitionKind.House, Hunger = card is "food prayer, need" ? 70 : 20,
                };
                break;
        }

        w.State.Demands.Add(demand);
        Assert.Equal(card.StartsWith("false charge", StringComparison.Ordinal), demand is Trial { IsFalse: true });
        w.State.RngStateValid = true;
        var sim = Simulation.Restore(config, w.State);
        return (sim, sim.State.Demands.Open.Single());
    }
}
