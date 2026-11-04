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
}
