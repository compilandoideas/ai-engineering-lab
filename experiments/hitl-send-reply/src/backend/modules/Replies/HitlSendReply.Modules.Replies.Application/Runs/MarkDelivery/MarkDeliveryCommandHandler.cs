using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Replies.Application.Abstractions.Runs;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Runs;

namespace HitlSendReply.Modules.Replies.Application.Runs.MarkDelivery;

/// <summary>
/// Records on the run what the channel reported for one of its replies. Idempotent: the first outcome
/// stands. A run this process is still driving is saved by its reviews too, so the report waits for
/// the run's gate: otherwise a review that read the run before the report would save over it.
/// </summary>
internal sealed class MarkDeliveryCommandHandler(IRunRepository runs, IActiveRuns active) : ICommandHandler<MarkDeliveryCommand>
{
    public async Task<Result> Handle(MarkDeliveryCommand command, CancellationToken cancellationToken)
    {
        if (active.Find(command.RunId) is not { } running)
        {
            return await RecordAsync(command, cancellationToken);
        }

        await running.Gate.WaitAsync(cancellationToken);
        try
        {
            return await RecordAsync(command, cancellationToken);
        }
        finally
        {
            running.Gate.Release();
        }
    }

    private async Task<Result> RecordAsync(MarkDeliveryCommand command, CancellationToken cancellationToken)
    {
        if (await runs.FindAsync(command.RunId, cancellationToken) is not { } run)
        {
            return Result.Failure(RunErrors.NotFound(command.RunId));
        }

        var recorded = run.RecordDelivery(command.TicketId, command.TextHash, command.Delivered, command.Error);
        if (recorded.IsFailure)
        {
            return recorded;
        }

        await runs.UpdateAsync(run, cancellationToken);
        return Result.Success();
    }
}
