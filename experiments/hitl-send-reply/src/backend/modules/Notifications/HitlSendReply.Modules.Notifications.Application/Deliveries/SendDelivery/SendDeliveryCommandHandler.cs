using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Notifications.Domain.Abstractions.Gateway;
using HitlSendReply.Modules.Notifications.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Notifications.Domain.Deliveries;

namespace HitlSendReply.Modules.Notifications.Application.Deliveries.SendDelivery;

/// <summary>
/// One attempt. A delivery already decided (Delivered or Failed) is not sent again, so a redelivered
/// event sends no second email. The attempt is saved either way; its outcome raises the delivery's
/// events, published with it.
/// </summary>
internal sealed class SendDeliveryCommandHandler(IDeliveryRepository deliveries, IEmailSender sender, TimeProvider time)
    : ICommandHandler<SendDeliveryCommand, DeliveryStatus>
{
    public async Task<Result<DeliveryStatus>> Handle(SendDeliveryCommand command, CancellationToken cancellationToken)
    {
        if (await deliveries.FindAsync(command.DeliveryId, cancellationToken) is not { } delivery)
        {
            return Result.Failure<DeliveryStatus>(DeliveryErrors.NotFound(command.DeliveryId));
        }

        if (delivery.Status != DeliveryStatus.Queued)
        {
            return delivery.Status;
        }

        var sent = await sender.SendAsync(delivery, cancellationToken);
        var recorded = sent.IsSuccess
            ? delivery.MarkDelivered(time.GetUtcNow())
            : delivery.RecordFailure(sent.Error.Description);
        if (recorded.IsFailure)
        {
            return Result.Failure<DeliveryStatus>(recorded.Error);
        }

        await deliveries.UpdateAsync(delivery, cancellationToken);

        return delivery.Status == DeliveryStatus.Queued
            ? Result.Failure<DeliveryStatus>(DeliveryErrors.NotSent(delivery.Id, delivery.Attempts, sent.Error.Description))
            : delivery.Status;
    }
}
