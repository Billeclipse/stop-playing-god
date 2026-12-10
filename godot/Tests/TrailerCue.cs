using Spg.Core;

namespace StopPlayingGod.Tests;

/// <summary>
/// One scripted player command of the trailer run (D96): queued when Core's tick is exactly <see cref="Tick"/>, so the
/// recorded run applies it at the start of the same tick as the planner's probe did and both runs stay identical.
/// </summary>
public sealed record TrailerCue(long Tick, ICommand Command, string Note);
