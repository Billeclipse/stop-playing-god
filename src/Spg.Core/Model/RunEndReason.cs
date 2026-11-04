namespace Spg.Core.Model;

/// <summary>How a run ended. The Verdict treats a deliberate Reset differently from a town that died out.</summary>
public enum RunEndReason
{
    Reset,
    Extinction,
}
