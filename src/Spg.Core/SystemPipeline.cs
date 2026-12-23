using Spg.Core.Systems;

namespace Spg.Core;

/// <summary>
/// The canonical order in which systems run each tick. Order is part of the rules (e.g. laws must see
/// decisions before they are carried out; deaths resolve last), so it is defined in exactly one place.
/// </summary>
public static class SystemPipeline
{
    /// <summary>Creates the default ordered list of systems.</summary>
    public static IReadOnlyList<ISimulationSystem> CreateDefault() =>
    [
        new NeedsSystem(),
        new AgingSystem(),
        new DecisionSystem(),
        new CharitySystem(),
        new MourningSystem(),
        new LawComplianceSystem(),
        new ActivitySystem(),
        new TieSystem(),
        new InfluenceSystem(),
        new FeelingSystem(),
        new TaleSystem(),
        new QuarrelSystem(),
        new RingleaderSystem(),
        new ProphetSystem(),
        new FoodSpoilageSystem(),
        new HousingSystem(),
        new RehousingSystem(),
        new ReproductionSystem(),
        new DemandSystem(),
        new EchoSystem(),
        new ChaosSystem(),
        new ChaosEventSystem(),
        new DivinePowerSystem(),
        new DeathSystem(),
        new StatsSystem(),
    ];
}
