namespace Spg.Core;

/// <summary>
/// A player action (bless, smite, set law, reset…). Commands are queued and applied at the start of the next
/// tick so player input can never interleave with rules mid-tick – that is what keeps runs replayable.
/// </summary>
public interface ICommand
{
    /// <summary>Applies the command. Returns false if it was rejected (e.g. not enough Divine Power).</summary>
    bool Apply(SimContext ctx);
}
