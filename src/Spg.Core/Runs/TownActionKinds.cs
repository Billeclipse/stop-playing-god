using Spg.Core.Model;

namespace Spg.Core.Runs;

/// <summary>
/// The vocabulary this game writes into the generic <see cref="Judgment.ActionLog"/>. verdict.json refers to
/// these strings, which is how the reusable criteria learn what "a punishment" means in this game.
/// </summary>
public static class TownActionKinds
{
    public const string Bless = "Bless";
    public const string Smite = "Smite";
    public const string Inspire = "Inspire";
    public const string Decree = "Decree";
    public const string Reset = "Reset";

    public const string ChaosRose = "ChaosRose";
    public const string ChaosFell = "ChaosFell";
    public const string TownLost = "TownLost";
    public const string TownRecovered = "TownRecovered";
    public const string Riot = "Riot";
    public const string Fire = "Fire";
    public const string Defiance = "Defiance";
    public const string Extinction = "Extinction";

    public const string GuiltyTag = "guilty";
    public const string OnlyCrimeTag = "only";

    /// <summary>Human-readable law names used in reasons.</summary>
    public static string LawName(LawId law) => law switch
    {
        LawId.LimitOfChildren => "Limit of Children",
        LawId.NoStealing => "No Stealing",
        LawId.RestDay => "Rest Day",
        LawId.Worship => "Worship",
        _ => law.ToString(),
    };
}
