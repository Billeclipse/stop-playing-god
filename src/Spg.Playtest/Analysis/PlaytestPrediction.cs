namespace Spg.Playtest.Analysis;

/// <summary>
/// What the pressure model (SimRunner's latency player, design-v0.2 §7) predicts for a player as fast as this one, on
/// the same seed and speed – next to what really happened. The analyzer fills everything but
/// <see cref="PredictedMissShare"/>, which only a host that can run the model (SimRunner) sets.
/// </summary>
/// <param name="SpeedName">The speed the player spent most unpaused time at.</param>
/// <param name="LatencySeconds">The player's median unpaused seconds per card.</param>
/// <param name="Command">The SimRunner command that runs the model for this seed and latency.</param>
/// <param name="RealMissShare">
/// Cards that timed out with no hover and no check, among all cards shown – the least the player can have missed.
/// </param>
/// <param name="RealTimeoutShare">
/// All cards that timed out, among all cards shown – the most. The real miss rate lies between the two: a card can run
/// out while it is being checked (the model counts that as missed), or be left to run out on purpose (it does not).
/// </param>
/// <param name="PredictedMissShare">The model's missed share for this seed at <see cref="SpeedName"/>, when known.</param>
public sealed record PlaytestPrediction(string SpeedName, double Speed, double LatencySeconds, string Command, double RealMissShare,
    double RealTimeoutShare, double? PredictedMissShare = null);
