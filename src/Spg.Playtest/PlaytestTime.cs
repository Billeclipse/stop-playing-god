namespace Spg.Playtest;

/// <summary>
/// When something happened, as the host saw it: the in-game tick and two real-time clocks since the run started –
/// wall seconds (paused time included) and unpaused seconds (only while time ran). The recorder never reads a clock;
/// the host passes this into every call, which keeps the log deterministic and testable.
/// </summary>
/// <param name="Tick">The simulation tick at that moment.</param>
/// <param name="Wall">Real seconds since the run started, paused time included.</param>
/// <param name="Unpaused">Real seconds since the run started while time was running.</param>
public readonly record struct PlaytestTime(long Tick, double Wall, double Unpaused);
