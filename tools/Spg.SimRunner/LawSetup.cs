using Spg.Core;
using Spg.Core.Commands;
using Spg.Core.Model;

namespace Spg.SimRunner;

/// <summary>Turns the <c>--laws</c> option ("none", "all" or "RestDay,Worship") into Decree commands at tick 0.</summary>
public static class LawSetup
{
    public static IReadOnlyList<LawId> Parse(string laws)
    {
        if (string.Equals(laws, "none", StringComparison.OrdinalIgnoreCase))
        {
            return [];
        }

        if (string.Equals(laws, "all", StringComparison.OrdinalIgnoreCase))
        {
            return Enum.GetValues<LawId>();
        }

        return laws.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(name => Enum.Parse<LawId>(name, ignoreCase: true))
            .ToList();
    }

    public static void Apply(Simulation sim, string laws)
    {
        foreach (var law in Parse(laws))
        {
            sim.Enqueue(new SetLawCommand(law, true));
        }
    }
}
