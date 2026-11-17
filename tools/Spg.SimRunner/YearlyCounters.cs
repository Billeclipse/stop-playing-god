using Spg.Core;
using Spg.Core.Model;

namespace Spg.SimRunner;

/// <summary>Formats one row of the yearly balancing table from the current simulation state.</summary>
public sealed class YearlyCounters(Simulation sim)
{
    public const string Header =
        "Year |  Pop | Kids | Adlt | Eldr | Hous | Food   | Hunger | Happy | Births | Deaths | Broken | Chaos";

    private int _lawsBrokenAtLastRow;

    public string Row(int year, int births, int deaths)
    {
        var v = sim.State.Villagers;
        var kids = v.Count(x => x.Stage == LifeStage.Child);
        var adults = v.Count(x => x.Stage == LifeStage.Adult);
        var elders = v.Count(x => x.Stage == LifeStage.Elder);
        var hunger = v.Count == 0 ? 0 : v.Average(x => x.Needs.Hunger);
        var happy = v.Count == 0 ? 0 : v.Average(x => x.Needs.Happiness);
        var broken = sim.State.Stats.LawsBroken - _lawsBrokenAtLastRow;
        _lawsBrokenAtLastRow = sim.State.Stats.LawsBroken;
        return $"{year,4} | {v.Count,4} | {kids,4} | {adults,4} | {elders,4} | {sim.State.Houses.Count,4} | {sim.State.Food,6:F0} | {hunger,6:F1} | {happy,5:F1} | {births,6} | {deaths,6} | {broken,6} | {sim.State.Chaos,5:F0}";
    }
}
