using Spg.Core;
using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Model;

namespace StopPlayingGod.Tests;

/// <summary>
/// A headless copy of the trailer's run (D96): the same seed and the same <see cref="TrailerCue"/>s at the same ticks,
/// stepped ahead of the recording so the planner knows where and when Core's events will happen. It only watches Core
/// and queues the commands it is told to – it decides nothing about the game. Every event is stamped with the tick
/// Core shows once the step that raised it is done (the tick the recorded run will wait for).
/// </summary>
public sealed class TrailerProbe : IDisposable
{
    private readonly GameSession _session;
    private readonly List<TrailerCue> _cues = new();
    private readonly List<(int Villager, LawId Law)> _stepBreaks = new();
    private bool _stepRiot;
    private TilePos? _stepFire;
    private bool _stepLost;

    public TrailerProbe(GameConfig config, long seed)
    {
        _session = new GameSession(config, seed);
        _session.On<LawBroken>(e => _stepBreaks.Add((e.VillagerId, e.Law)));
        _session.On<RiotBroke>(_ => _stepRiot = true);
        _session.On<HouseBurned>(e => _stepFire = e.Tile);
        _session.On<TownLost>(_ => _stepLost = true);
    }

    public Simulation Sim => _session.Simulation;

    public long Tick => Sim.State.Tick;

    public int HourOfDay => Sim.Clock.HourOfDay(Tick);

    /// <summary>The commands queued so far, in tick order.</summary>
    public IReadOnlyList<TrailerCue> Cues => _cues;

    /// <summary>Laws broken in the last step (who, which law).</summary>
    public IReadOnlyList<(int Villager, LawId Law)> Breaks => _stepBreaks;

    /// <summary>A riot broke out in the last step.</summary>
    public bool Riot => _stepRiot;

    /// <summary>The plot of a house that burned in the last step, if any.</summary>
    public TilePos? Fire => _stepFire;

    /// <summary>Core called the town lost in the last step.</summary>
    public bool Lost => _stepLost;

    /// <summary>A fresh probe that replays <paramref name="cues"/> up to <paramref name="tick"/> (for trying a choice).</summary>
    public static TrailerProbe Replay(GameConfig config, long seed, IReadOnlyList<TrailerCue> cues, long tick)
    {
        var probe = new TrailerProbe(config, seed);
        var next = 0;
        while (probe.Tick < tick)
        {
            while (next < cues.Count && cues[next].Tick == probe.Tick)
            {
                probe.Cue(cues[next].Command, cues[next].Note);
                next++;
            }

            probe.Step();
        }

        while (next < cues.Count && cues[next].Tick == probe.Tick)
        {
            probe.Cue(cues[next].Command, cues[next].Note);
            next++;
        }

        return probe;
    }

    /// <summary>Queues a command now: Core applies it at the start of the next tick, as in the recorded run.</summary>
    public void Cue(ICommand command, string note)
    {
        _cues.Add(new TrailerCue(Tick, command, note));
        Sim.Enqueue(command);
    }

    /// <summary>One tick; afterwards <see cref="Breaks"/>, <see cref="Riot"/>, <see cref="Fire"/> and <see cref="Lost"/> describe it.</summary>
    public void Step()
    {
        _stepBreaks.Clear();
        _stepRiot = false;
        _stepFire = null;
        _stepLost = false;
        Sim.Tick();
    }

    /// <summary>Steps until the tick is <paramref name="tick"/> (or the run ended).</summary>
    public void StepTo(long tick)
    {
        while (Tick < tick && !Sim.State.RunEnded)
        {
            Step();
        }
    }

    /// <summary>The next tick at or after now whose hour of the day is <paramref name="hour"/>.</summary>
    public long NextHour(int hour) => NextHour(Tick, hour);

    /// <summary>The first tick at or after <paramref name="from"/> whose hour of the day is <paramref name="hour"/>.</summary>
    public long NextHour(long from, int hour)
    {
        var day = Sim.Clock.TicksPerDay;
        var at = from - Sim.Clock.HourOfDay(from) + hour;
        return at >= from ? at : at + day;
    }

    public void Dispose() => _session.Dispose();
}
