using Spg.Core.Model;

namespace Spg.Core.Commands;

/// <summary>
/// Grant a prayer – v0.1's command, kept as a thin alias of <see cref="AnswerDemandCommand"/> with the prayer's one
/// option, so saves and scripts that queued it still work. Removed once nothing uses it.
/// </summary>
public sealed record GrantPetitionCommand(int PetitionId) : ICommand
{
    public bool Apply(SimContext ctx) => new AnswerDemandCommand(PetitionId, Petition.GrantOption).Apply(ctx);
}
