namespace StopPlayingGod.Tests;

/// <summary>
/// One shot of the trailer's card beat (D96): from <see cref="Start"/> the camera closes on <see cref="Subject"/> (the
/// petitioner or the accused; null = the plaza, for strangers) while the cards open at that moment are answered at
/// <see cref="Answers"/>. A seed that never has a prayer, a trial and strangers open together needs two or three shots.
/// </summary>
public sealed record TrailerCardShot(long Start, int? Subject, long[] Answers);
