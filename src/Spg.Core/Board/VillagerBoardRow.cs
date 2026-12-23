using Spg.Core.Model;

namespace Spg.Core.Board;

/// <summary>
/// One line of the villager board: what the player needs to pick someone out of a crowd. A value type so a host can
/// refresh hundreds of rows without allocating per row.
/// </summary>
/// <param name="Id">Villager id (select them with it).</param>
/// <param name="FullName">Name and family name.</param>
/// <param name="AgeYears">Age in years (<see cref="SimContext.YearsOld"/>).</param>
/// <param name="Stage">Life stage.</param>
/// <param name="Happiness">0–100.</param>
/// <param name="LawsBroken">Laws broken in their whole life.</param>
/// <param name="LawKinds">Which laws they have broken (a live, read-only view; empty if none).</param>
/// <param name="LastLawBrokenTick">When they last broke one (null if never).</param>
/// <param name="BrokeRecently">Broke a law this year, so a smite would be guilty (<see cref="Demands.DemandFacts.IsGuilty"/>).</param>
/// <param name="HomeId">House they live in (null if homeless).</param>
/// <param name="Friends">How many friends they have.</param>
/// <param name="Grudges">How many people they hold a grudge against.</param>
/// <param name="IsRingleader">They stir their friends against the laws.</param>
/// <param name="IsProphet">They are the town's prophet.</param>
public readonly record struct VillagerBoardRow(
    int Id,
    string FullName,
    double AgeYears,
    LifeStage Stage,
    double Happiness,
    int LawsBroken,
    IReadOnlyList<LawId> LawKinds,
    long? LastLawBrokenTick,
    bool BrokeRecently,
    int? HomeId,
    int Friends,
    int Grudges,
    bool IsRingleader,
    bool IsProphet);
