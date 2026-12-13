using Spg.Core.Commands;
using Spg.Core.Events;
using Spg.Core.Judgment;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Runs;
using Spg.Core.Serialization;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Commands;

/// <summary>
/// Pause is for looking, not answering (design-v0.2 §2.1, §2.4), but only commands *issued* while paused are refused.
/// An answer issued while time ran stays queued through a pause and wins at the next tick (QA B04, D98).
/// </summary>
public sealed class PauseCommandTests
{
    [Fact]
    public void AnAnswerGivenWhileRunning_SurvivesAPausedCommand_AndAppliesAtTheNextTick()
    {
        var (sim, demand, option) = WithOpenDemand();
        var rejected = Collect<CommandRejected>(sim);
        var answered = Collect<DemandAnswered>(sim);

        sim.Enqueue(new AnswerDemandCommand(demand.Id, option));           // running: the click lands
        sim.IssueWhilePaused(new BlessCommand(sim.Layout.Plaza));          // Space, then B while paused

        var refused = Assert.Single(rejected);
        Assert.Equal(nameof(BlessCommand), refused.Command);
        Assert.Equal(Simulation.TimeStandsStill, refused.Reason);
        Assert.Equal(1, sim.PendingCommands);
        Assert.Empty(answered);

        sim.Tick();                                                        // unpaused
        var answer = Assert.Single(answered);
        Assert.Equal(demand.Id, answer.DemandId);
        Assert.Equal(option, answer.OptionId);
        Assert.DoesNotContain(sim.State.Demands.Open, d => d.Id == demand.Id);
        Assert.Single(rejected);
    }

    [Fact]
    public void AnAnswerOnACardsLastTick_StillWins_AfterAPausedCommand()
    {
        var (sim, demand, option) = WithOpenDemand();
        var timedOut = Collect<DemandTimedOut>(sim);
        var answered = Collect<DemandAnswered>(sim);
        sim.Run(demand.ExpiresTick - sim.State.Tick);                      // the next tick is the one it times out on
        Assert.Contains(sim.State.Demands.Open, d => d.Id == demand.Id);
        Assert.True(TimesOutNextTick(sim, demand.Id), "the setup must stand on the card's last tick");

        sim.Enqueue(new AnswerDemandCommand(demand.Id, option));
        sim.IssueWhilePaused(new SetLawCommand(WorshipLaw.Key, true));
        sim.Tick();

        Assert.Equal(demand.Id, Assert.Single(answered).DemandId);
        Assert.DoesNotContain(timedOut, t => t.DemandId == demand.Id);
    }

    [Fact]
    public void AnAnswerThenPauseThenUnpause_AppliesOnTheNextTick_ExactlyOnce()
    {
        var (sim, demand, option) = WithOpenDemand();
        var rejected = Collect<CommandRejected>(sim);
        var answered = Collect<DemandAnswered>(sim);
        var tick = sim.State.Tick;

        sim.Enqueue(new AnswerDemandCommand(demand.Id, option));
        // Paused, nothing done: a pause is simply no ticks. Unpause:
        sim.Tick();
        var logged = sim.State.Log.BySource(ActionSource.Player).ToList();
        sim.Run(5);

        var answer = Assert.Single(answered);
        Assert.Equal(tick, answer.Tick);
        Assert.Empty(rejected);
        Assert.Equal(0, sim.PendingCommands);
        Assert.NotEmpty(logged);
        Assert.All(logged, a => Assert.Equal(tick, a.Tick));
        Assert.Equal(logged.Count, sim.State.Log.BySource(ActionSource.Player).Count());
    }

    [Fact]
    public void AnAnswerIssuedWhilePaused_IsStillRejected_AndTheCardStaysOpen()
    {
        var (sim, demand, option) = WithOpenDemand();
        var rejected = Collect<CommandRejected>(sim);
        var answered = Collect<DemandAnswered>(sim);

        sim.IssueWhilePaused(new AnswerDemandCommand(demand.Id, option));
        Assert.Equal(Simulation.TimeStandsStill, Assert.Single(rejected).Reason);
        Assert.Equal(0, sim.PendingCommands);
        Assert.Contains(sim.State.Demands.Open, d => d.Id == demand.Id);

        sim.Tick();
        Assert.Empty(answered);
        Assert.Empty(sim.State.Log.BySource(ActionSource.Player));
    }

    [Fact]
    public void TheResetWhilePaused_WithNothingQueued_EndsTheRunAtOnce()
    {
        var sim = new Simulation(TestConfig.Default, 4);
        sim.Run(100);
        var tick = sim.State.Tick;
        var rejected = Collect<CommandRejected>(sim);

        sim.IssueWhilePaused(new ResetCommand());

        Assert.True(sim.State.RunEnded);
        Assert.Equal(tick, sim.State.Tick);
        Assert.Equal(RunEndReason.Reset, sim.Summary!.EndReason);
        Assert.Empty(rejected);
        Assert.Equal(0, sim.PendingCommands);
    }

    [Fact]
    public void TheResetWhilePaused_AfterARunningAnswer_AppliesTheAnswerFirst()
    {
        var (sim, demand, option) = WithOpenDemand();
        var answered = Collect<DemandAnswered>(sim);
        var ended = Collect<RunEnded>(sim);

        sim.Enqueue(new AnswerDemandCommand(demand.Id, option));
        sim.IssueWhilePaused(new ResetCommand());

        Assert.True(sim.State.RunEnded);
        Assert.Equal(demand.Id, Assert.Single(answered).DemandId);
        Assert.Equal(RunEndReason.Reset, Assert.Single(ended).Reason);
    }

    /// <summary>A run (seed 42) with its first card open, power to pay for any option, and a choosable non-default answer.</summary>
    private static (Simulation Sim, Demand Demand, string Option) WithOpenDemand()
    {
        var sim = new Simulation(TestConfig.Default, 42);
        var limit = sim.Clock.TicksPerYear * 40;
        while (sim.State.Demands.Open.Count == 0 && sim.State.Tick < limit && !sim.State.RunEnded)
        {
            sim.Tick();
        }

        var demand = Assert.Single(sim.State.Demands.Open.Take(1));
        sim.State.DivinePower = sim.Config.DivinePower.Max;
        var option = demand.Options.FirstOrDefault(o => o.Choosable && !o.IsDefault) ?? demand.Options.First(o => o.Choosable);
        return (sim, demand, option.Id);
    }

    /// <summary>True when, left alone, the next tick times the card out (checked on a serialised copy).</summary>
    private static bool TimesOutNextTick(Simulation sim, int demandId)
    {
        var copy = Simulation.Restore(sim.Config, TownStateSerializer.Deserialize(TownStateSerializer.Serialize(sim.State)));
        var timedOut = Collect<DemandTimedOut>(copy);
        copy.Tick();
        return timedOut.Any(t => t.DemandId == demandId);
    }

    private static List<T> Collect<T>(Simulation sim)
        where T : IDomainEvent
    {
        var list = new List<T>();
        sim.Events.Subscribe<T>(list.Add);
        return list;
    }
}
