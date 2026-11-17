using Spg.Core;
using Spg.Core.Commands;
using Spg.Core.Config;
using Spg.Core.Model;

namespace Spg.SimRunner;

/// <summary>Turns the <c>--laws</c> option ("none", "all" or "RestDay,Worship") into Decree commands at tick 0.</summary>
public static class LawSetup
{
    public static IReadOnlyList<LawId> Parse(string laws, LawsConfig config)
    {
        if (string.Equals(laws, "none", StringComparison.OrdinalIgnoreCase))
        {
            return [];
        }

        if (string.Equals(laws, "all", StringComparison.OrdinalIgnoreCase))
        {
            return config.Definitions.Select(d => d.Id).ToList();
        }

        return laws.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(name => config.Definitions.FirstOrDefault(d => string.Equals(d.Id.Value, name, StringComparison.OrdinalIgnoreCase))?.Id
                            ?? throw new ArgumentException($"Unknown law '{name}' ({string.Join(", ", config.Definitions.Select(d => d.Id))})."))
            .ToList();
    }

    public static void Apply(Simulation sim, string laws)
    {
        foreach (var law in Parse(laws, sim.Config.Laws))
        {
            sim.Enqueue(new SetLawCommand(law, true));
        }
    }
}
