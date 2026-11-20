using System.Text.Json.Serialization;
using Spg.Playtest.Records;

namespace Spg.Playtest;

/// <summary>
/// One thing that happened during a playtest, stamped with the tick and both real-time clocks
/// (<see cref="PlaytestTime"/>). JSON-polymorphic on <c>"$type"</c> (like <c>Demand</c>'s <c>"$demand"</c>, D85), so a
/// log is one ordered list of records of different kinds. Plain data: only <see cref="PlaytestRecorder"/> writes them,
/// only <see cref="PlaytestAnalyzer"/> interprets them.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(CardShownRecord), "cardShown")]
[JsonDerivedType(typeof(CardHoveredRecord), "cardHovered")]
[JsonDerivedType(typeof(FindPressedRecord), "findPressed")]
[JsonDerivedType(typeof(InspectedRecord), "inspected")]
[JsonDerivedType(typeof(HouseHoveredRecord), "houseHovered")]
[JsonDerivedType(typeof(BoardToggledRecord), "boardToggled")]
[JsonDerivedType(typeof(AnsweredRecord), "answered")]
[JsonDerivedType(typeof(TimedOutRecord), "timedOut")]
[JsonDerivedType(typeof(DroppedRecord), "dropped")]
[JsonDerivedType(typeof(CommandRejectedRecord), "commandRejected")]
[JsonDerivedType(typeof(SpeedChangedRecord), "speedChanged")]
[JsonDerivedType(typeof(PowerUsedRecord), "powerUsed")]
[JsonDerivedType(typeof(EchoFiredRecord), "echoFired")]
[JsonDerivedType(typeof(MarkerRecord), "marker")]
[JsonDerivedType(typeof(TownSampleRecord), "townSample")]
[JsonDerivedType(typeof(RunEndedRecord), "runEnded")]
[JsonDerivedType(typeof(EndAnswersRecord), "endAnswers")]
public abstract record PlaytestRecord
{
    [JsonPropertyOrder(-1)]
    public required long Tick { get; init; }

    /// <summary>Real seconds since the run started, paused time included.</summary>
    [JsonPropertyOrder(-1)]
    public required double Wall { get; init; }

    /// <summary>Real seconds since the run started while time was running.</summary>
    [JsonPropertyOrder(-1)]
    public required double Unpaused { get; init; }

    /// <summary>The record's moment as a <see cref="PlaytestTime"/>.</summary>
    [JsonIgnore]
    public PlaytestTime At => new(Tick, Wall, Unpaused);
}
