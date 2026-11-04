using Spg.Core;

namespace Spg.SimRunner;

/// <summary>Turns the <c>--laws</c> option into commands (laws arrive in M3; until then only "none" is valid).</summary>
public static class LawSetup
{
    public static void Apply(Simulation sim, string laws)
    {
        if (!string.Equals(laws, "none", StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine("Laws are not implemented yet; running with none.");
        }
    }
}
