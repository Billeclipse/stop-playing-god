namespace Spg.Core.Model;

/// <summary>
/// One grudge between two feuding families, as it stood when the feud came before the god: who holds it against whom,
/// since when and why. Names are kept, so the facts stay readable if one of them dies during the countdown.
/// </summary>
/// <param name="HolderId">Who holds it.</param>
/// <param name="HolderName">Their full name.</param>
/// <param name="TargetId">Whom it is against.</param>
/// <param name="TargetName">Their full name.</param>
/// <param name="SinceTick">When it began.</param>
/// <param name="Cause">What it is about.</param>
/// <param name="HolderInA">True if the holder belongs to the first family on the card, so the target to the second.</param>
public sealed record CrossedGrudge(int HolderId, string HolderName, int TargetId, string TargetName, long SinceTick, TieCause Cause, bool HolderInA);
