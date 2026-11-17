using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Systems;

namespace Spg.Core.Commands;

/// <summary>
/// Answer a prayer. Core decides what that means: a house prayer finishes the next house at once and the petitioner's
/// household moves in, a food prayer is a Bless on the petitioner's home, a repeal prayer is a Decree lifting the law. Each is recorded as that act,
/// marked as asked for, so the Verdict sees a granted prayer exactly as it sees the same act done unasked – plus
/// how the god listened.
/// </summary>
public sealed record GrantPetitionCommand(int PetitionId) : ICommand
{
    public bool Apply(SimContext ctx)
    {
        var state = ctx.State;
        var petition = state.Petitions.Find(p => p.Id == PetitionId);
        var petitioner = petition is null ? null : ctx.FindVillager(petition.VillagerId);
        if (petition is null || petitioner is null)
        {
            return Reject(ctx, "That prayer has passed.");
        }

        switch (petition.Kind)
        {
            case PetitionKind.House:
                if (!PetitionSystem.HasRoomForAHouse(ctx))
                {
                    return Reject(ctx, "The valley is full – there is nowhere to raise a house.");
                }

                if (!ctx.TrySpendPower(petition.Cost, nameof(GrantPetitionCommand)))
                {
                    return false;
                }

                // The god does the builders' work: whatever is left of the next house is done now – and it is the
                // petitioner's. (Left to the morning's rehousing it went to whoever was most crowded.)
                if (ActivitySystem.Build(ctx, ctx.Config.Work.HouseCost) is { } raised)
                {
                    RehousingSystem.MoveHousehold(ctx, petitioner, raised);
                }

                break;
            case PetitionKind.Food:
                if (!ctx.TrySpendPower(petition.Cost, nameof(GrantPetitionCommand)))
                {
                    return false;
                }

                BlessCommand.Give(ctx, ctx.FindHouse(petitioner.HomeId)?.Tile ?? petitioner.Tile, asked: true);
                break;
            default:
                if (petition.Law is not { } law || !SetLawCommand.Change(ctx, law, enabled: false, asked: true))
                {
                    return false;
                }

                break;
        }

        var cfg = ctx.Config.Petitions;
        state.Petitions.Remove(petition);
        PetitionSystem.TouchHousehold(ctx, petitioner, cfg.GrantedHappiness, cfg.GrantedFaith);
        var texts = petition.Deserved ? cfg.Kind(petition.Kind).Need : cfg.Kind(petition.Kind).Whim;
        ctx.Publish(new PetitionGranted(ctx.Tick, petition.Id, petition.Kind, petition.VillagerId, petition.Deserved,
            PetitionSystem.Text(ctx, texts.Granted, petitioner, petition.Law)));
        return true;
    }

    private static bool Reject(SimContext ctx, string reason)
    {
        ctx.Publish(new CommandRejected(ctx.Tick, nameof(GrantPetitionCommand), reason));
        return false;
    }
}
