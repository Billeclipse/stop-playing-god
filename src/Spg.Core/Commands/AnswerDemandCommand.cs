using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Systems;

namespace Spg.Core.Commands;

/// <summary>
/// The god answers an open demand with one of the options its card offers. Core decides what that means (the demand's
/// kind applies it); an answer that cannot be applied now – the demand has passed, the option is unknown or not a
/// button, power is short – is rejected and the card stays open.
/// </summary>
public sealed record AnswerDemandCommand(int DemandId, string OptionId) : ICommand
{
    public bool Apply(SimContext ctx)
    {
        var demand = ctx.State.Demands.Find<Demand>(DemandId);
        if (demand is null)
        {
            ctx.Publish(new CommandRejected(ctx.Tick, nameof(AnswerDemandCommand), "That moment has passed."));
            return false;
        }

        if (demand.Option(OptionId) is not { Choosable: true } option)
        {
            ctx.Publish(new CommandRejected(ctx.Tick, nameof(AnswerDemandCommand), $"'{OptionId}' is not an answer to this."));
            return false;
        }

        return DemandSystem.Answer(ctx, demand, option);
    }
}
