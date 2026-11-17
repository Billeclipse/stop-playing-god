namespace Spg.Core.Model;

/// <summary>Why a villager died. Kept explicit because the Verdict cares a lot about *how* people died.</summary>
public enum DeathCause
{
    OldAge,
    Starvation,
    Smitten,
    Fire,
    Riot,
    Reset,

    /// <summary>Killed by the town's own judgment – a mob, when the god let it judge a trial in a restless town.</summary>
    Mob,
}
