namespace Spg.Core.Config;

/// <summary>
/// The calendar. Years are deliberately short (few days) so that generations pass within a play session.
/// </summary>
public sealed record TimeConfig
{
    /// <summary>In-game hours advanced by one <c>Simulation.Tick()</c>.</summary>
    public required int HoursPerTick { get; init; }

    public required int HoursPerDay { get; init; }

    public required int DaysPerYear { get; init; }

    /// <summary>
    /// Seasons per year (4: spring, summer, autumn, winter). Seasons drive the harvest and the Rest Day, which falls
    /// on the last day of each season – or once a year when a season is shorter than a day.
    /// </summary>
    public required int SeasonsPerYear { get; init; }

    /// <summary>Night is [NightStartHour, 24) ∪ [0, NightEndHour).</summary>
    public required int NightStartHour { get; init; }

    public required int NightEndHour { get; init; }
}
