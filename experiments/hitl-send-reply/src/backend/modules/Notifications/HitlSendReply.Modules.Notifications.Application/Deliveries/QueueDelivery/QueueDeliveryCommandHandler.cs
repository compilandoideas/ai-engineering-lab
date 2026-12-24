using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Notifications.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Notifications.Domain.Deliveries;

namespace HitlSendReply.Modules.Notifications.Application.Deliveries.QueueDelivery;

/// <summary>
/// Idempotent by reply (run, ticket, text hash): an event delivered twice, or retried, finds the
/// delivery it queued the first time instead of queuing a second email.
/// </summary>
internal sealed class QueueDeliveryCommandHandler(IDeliveryRepository deliveries, TimeProvider time)
    : ICommandHandler<QueueDeliveryCommand, Guid>
{
    public async Task<Result<Guid>> Handle(QueueDeliveryCommand command, CancellationToken cancellationToken)
    {
        if (await deliveries.FindByReplyAsync(command.RunId, command.TicketId, command.TextHash, cancellationToken) is { } queued)
        {
            return queued.Id;
        }

        var delivery = Delivery.Queue(
            Guid.CreateVersion7(),
            command.RunId,
            command.TicketId,
            command.TextHash,
            command.Recipient,
            command.Subject,
            command.Body,
            command.Language,
            time.GetUtcNow(),
            command.CustomerMessage);
        await deliveries.AddAsync(delivery, cancellationToken);

        return delivery.Id;
    }
}
