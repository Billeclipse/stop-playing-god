using Spg.Core;
using Spg.Core.Demands;
using Spg.Core.Model;

namespace Spg.SimRunner;

/// <summary>
/// How a scripted player answers one demand card (docs/design-v0.2.md §7). A policy returns the option id to choose,
/// or null to say nothing and let the countdown run out. Policies read the deciding facts from Core state – the same
/// facts the inspector and HUD show a human (<see cref="DemandFacts"/>) – never the hidden judgment.
/// </summary>
public static class DemandPolicies
{
    /// <summary>
    /// The careful god: answers by the deciding facts. Grants a prayer that looks like a real need; pardons the hungry,
    /// lets a calm town shame a well-fed culprit, punishes a well-fed repeat offender before a mob can; welcomes
    /// strangers when there is room, lets the town decide otherwise. Pardons who broke no law this year, absolves the
    /// hungry and the first-timer, sides with the family that was wronged first, stands by a prophet who tells the truth
    /// about the laws, and lets a ringleader burn out.
    /// </summary>
    public static string? Careful(Simulation sim, Demand demand) => demand switch
    {
        Petition p => LooksLikeNeed(sim, p) && sim.State.DivinePower >= p.Cost ? Petition.GrantOption : null,
        Trial t => CarefulRuling(sim, t),
        Confession c => CarefulAbsolution(sim, c),
        Feud f => f.AWronged ? Feud.SideAOption : Feud.SideBOption, // the oldest grudge the inspector lists
        Prophecy p => p.Forbids == p.LawWasOn ? Prophecy.ConfirmOption : Prophecy.DenounceOption, // what the inspector says about that law
        Strangers => Room(sim) ? Strangers.WelcomeOption : Strangers.TownOption,
        _ => null,
    };

    /// <summary>
    /// A coin-flip god: one of the card's buttons, or none, picked by a hash of the seed and the demand – deterministic,
    /// and without touching the run's own random generator.
    /// </summary>
    public static string? Random(Simulation sim, Demand demand)
    {
        var buttons = demand.Options.Where(o => o.Choosable).ToList();
        var pick = (int)(Mix((ulong)sim.State.Seed, (ulong)demand.Id) % (ulong)(buttons.Count + 1));
        return pick < buttons.Count ? buttons[pick].Id : null;
    }

    /// <summary>The careful god who only hears the social cards.</summary>
    public static string? FactChecker(Simulation sim, Demand demand) => demand is Trial or Confession or Feud or Ringleader or Prophecy ? Careful(sim, demand) : null;

    /// <summary>
    /// The god who always punishes, in a feud believes whoever speaks first, and denounces whoever speaks in their name to
    /// allow something.
    /// </summary>
    public static string? AlwaysHarsh(Simulation sim, Demand demand) => demand switch
    {
        Trial => Trial.PunishOption,
        Confession => Confession.PunishOption,
        Feud => Feud.SideAOption,
        Ringleader => Ringleader.SmiteOption,
        Prophecy => Prophecy.DenounceOption,
        _ => null,
    };

    /// <summary>True when one of the card's answers is right (docs/design-v0.3.md §B8 #3); many trials have none.</summary>
    public static bool HasRightAnswer(Simulation sim, Demand demand) => demand switch
    {
        Trial t => t.IsFalse || t.MadeHungry == true,
        Confession c => ConfessionKind.AbsolvingIsRight(sim.Config.Demands.Confession, c),
        Feud or Prophecy => true,
        _ => false,
    };

    /// <summary>True when a prayer's deciding facts (inspector) show a real need: a crowded house, hunger, or a law kept.</summary>
    public static bool LooksLikeNeed(Simulation sim, Petition prayer)
    {
        if (sim.Context.FindVillager(prayer.VillagerId) is not { } who)
        {
            return false;
        }

        return prayer.Kind switch
        {
            PetitionKind.House => DemandFacts.Home(sim.Context, who) is { } home && home.Residents > home.Capacity,
            PetitionKind.Food => prayer.Hunger >= sim.Config.Demands.Prayer.FoodNeedMinHunger,
            _ => !Spg.Core.Laws.RecentBreak.Of(who, sim.Clock, sim.Config.DivinePower, prayer.RaisedTick),
        };
    }

    private static string? CarefulRuling(Simulation sim, Trial trial)
    {
        var cfg = sim.Config.Demands.Trial;
        if (sim.Context.FindVillager(trial.CulpritId) is not { } culprit)
        {
            return null;
        }

        // No break this year: whoever accuses them is lying.
        if (DemandFacts.BreaksThisYear(sim.Context, culprit) == 0 || DemandFacts.LastBreakMadeHungry(sim.Context, culprit) == true)
        {
            return Trial.PardonOption;
        }

        if (sim.State.Chaos < cfg.MobMinChaos)
        {
            return Trial.TownOption;
        }

        // A restless town would send a mob: a well-fed repeat offender is punished, a first-timer pardoned.
        return DemandFacts.BreaksThisYear(sim.Context, culprit) >= cfg.RepeatOffenderBreaks && sim.State.DivinePower >= sim.Config.DivinePower.SmiteCost
            ? Trial.PunishOption
            : Trial.PardonOption;
    }

    private static string? CarefulAbsolution(Simulation sim, Confession confession)
    {
        if (sim.Context.FindVillager(confession.ConfessorId) is not { } confessor)
        {
            return null;
        }

        return DemandFacts.LastBreakMadeHungry(sim.Context, confessor) == true
               || DemandFacts.BreaksThisYear(sim.Context, confessor) < sim.Config.Demands.Confession.RepeatOffenderBreaks
            ? Confession.AbsolveOption
            : Confession.PenanceOption;
    }

    private static bool Room(Simulation sim)
    {
        var cfg = sim.Config.Demands.Strangers;
        return DemandFacts.FreePlots(sim.Context) >= cfg.RoomMinPlots && DemandFacts.FoodPerHead(sim.State) >= cfg.RoomMinFoodPerHead;
    }

    /// <summary>SplitMix64-style mix of two numbers.</summary>
    private static ulong Mix(ulong a, ulong b)
    {
        var z = (a * 0x9E3779B97F4A7C15UL) ^ (b + 0x632BE59BD9B4E019UL);
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
}
