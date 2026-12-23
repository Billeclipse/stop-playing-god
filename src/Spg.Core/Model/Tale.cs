namespace Spg.Core.Model;

/// <summary>
/// Something people saw and will tell their friends the next day – then it is over: gossip goes one hop. Saved with the
/// town, so a tale survives a save between the day it happened and the day it is told.
/// </summary>
/// <param name="Kind">What it is about.</param>
/// <param name="SubjectId">The thief, the dead, the pardoned or the absolved.</param>
/// <param name="SubjectName">Kept because the dead leave the town's state.</param>
/// <param name="Tick">When it happened.</param>
/// <param name="TellerIds">Who saw it, in id order.</param>
public sealed record Tale(TaleKind Kind, int SubjectId, string SubjectName, long Tick, IReadOnlyList<int> TellerIds);
