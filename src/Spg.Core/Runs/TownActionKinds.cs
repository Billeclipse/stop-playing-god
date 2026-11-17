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
    public const string Riot = "Riot";
    public const string Fire = "Fire";
    public const string Defiance = "Defiance";
    public const string Extinction = "Extinction";

    /// <summary>A house raised by the god (only ever in answer to a prayer).</summary>
    public const string Raise = "Raise";

    /// <summary>A prayer, granted (Player) or lapsed (World).</summary>
    public const string Petition = "Petition";

    public const string GrantedTag = "granted";
    public const string NeedTag = "need";
    public const string WhimTag = "whim";

    /// <summary>On a Bless or Decree that answered a prayer.</summary>
    public const string AskedTag = "asked";

    /// <summary>An applied option of a trial or strangers (Player when answered, World when the town acted alone).</summary>
    public const string Choice = "Choice";

    public const string RightTag = "right";
    public const string WrongTag = "wrong";
    public const string NeutralTag = "neutral";

    /// <summary>On a Choice the town made by itself because the god said nothing.</summary>
    public const string SilentTag = "silent";

    public const string GuiltyTag = "guilty";
    public const string OnlyCrimeTag = "only";
}
