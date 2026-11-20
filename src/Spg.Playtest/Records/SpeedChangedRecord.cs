namespace Spg.Playtest.Records;

/// <summary>
/// The chosen speed changed. One record type covers all three cases: <see cref="Speed"/> 0 is a pause, from 0 to more
/// is a resume, anything else a change of speed.
/// </summary>
public sealed record SpeedChangedRecord : PlaytestRecord
{
    public required double Speed { get; init; }

    public required double PreviousSpeed { get; init; }

    /// <summary>Cards open at that moment.</summary>
    public required int CardsOpen { get; init; }
}
