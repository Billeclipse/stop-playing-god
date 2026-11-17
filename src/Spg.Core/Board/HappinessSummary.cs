namespace Spg.Core.Board;

/// <summary>
/// The town's mood at a glance: how many villagers are happy, OK and unhappy (thresholds in
/// <c>presentation.boardHappyAtLeast</c> / <c>boardUnhappyBelow</c>).
/// </summary>
public readonly record struct HappinessSummary(int Happy, int Ok, int Unhappy)
{
    public int Total => Happy + Ok + Unhappy;
}
