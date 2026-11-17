using Spg.Core.Model;

namespace Spg.Core.Demands;

/// <summary>
/// The rules of one kind of demand (prayer, trial, strangers…): who can raise it, what each option does, and how the
/// Verdict sees it. <see cref="Systems.DemandSystem"/> owns the queue, the countdowns and the events every kind shares;
/// a kind owns only what is particular to it – adding a kind is one class plus its config, like adding a law.
/// Implementations are stateless: all state lives in <see cref="TownState"/>.
/// </summary>
public interface IDemandKind
{
    /// <summary>The kind's id (<see cref="Demand.KindId"/>).</summary>
    string Id { get; }

    /// <summary>
    /// Raises a demand of this kind now if anyone can make it (may draw random numbers), giving it the next id of
    /// <see cref="TownState.Demands"/>; null when nobody can. The caller puts it in the queue.
    /// </summary>
    Demand? Raise(SimContext ctx);

    /// <summary>True when the demand can no longer be answered (its subject is gone, the thing asked for is moot).</summary>
    bool IsMoot(SimContext ctx, Demand demand);

    /// <summary>
    /// Applies <paramref name="option"/> – chosen by the god, or the default when the countdown ran out
    /// (<paramref name="silent"/>). Returns how the Verdict judges it, or null if it cannot be applied now (a
    /// <see cref="Events.CommandRejected"/> has been published and the demand stays open).
    /// </summary>
    DemandJudgment? Apply(SimContext ctx, Demand demand, DemandOption option, bool silent);

    /// <summary>The god can no longer answer (THE RESET, or the town is lost): whatever this kind owes the record.</summary>
    void CloseUnanswered(SimContext ctx, Demand demand);

    /// <summary>
    /// The demand's subject was smitten by a plain Smite while it was open. Returns how the Verdict judges that (it is
    /// then logged as an answer with the default option), or null when the demand simply drops unjudged.
    /// </summary>
    DemandJudgment? OnSubjectSmitten(SimContext ctx, Demand demand, Villager subject);
}
