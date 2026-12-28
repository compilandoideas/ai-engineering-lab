using HitlSendReply.Common.Application.Exceptions;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Notifications.Domain.Abstractions.Gateway;
using HitlSendReply.Modules.Notifications.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Notifications.Domain.Deliveries;

namespace HitlSendReply.Modules.Notifications.Application.Deliveries.SendDelivery;

/// <summary>
/// One attempt. It claims the delivery and saves the claim before it talks to the mail server: of
/// two attempts at once only one save goes through, and the other sends nothing. A delivery already
/// decided, or claimed by an attempt still at work, is not sent again, so a redelivered event sends
/// no second email. A claim left by a process that died is taken over once it is old enough. The
/// outcome is saved either way and raises the delivery's events, published with it.
/// </summary>
internal sealed class SendDeliveryCommandHandler(IDeliveryRepository deliveries, IEmailSender sender, TimeProvider time)
    : ICommandHandler<SendDeliveryCommand, DeliveryStatus>
{
    public async Task<Result<DeliveryStatus>> Handle(SendDeliveryCommand command, CancellationToken cancellationToken)
    {
        if (await deliveries.FindAsync(command.DeliveryId, cancellationToken) is not { } delivery)
            return Result.Failure<DeliveryStatus>(DeliveryErrors.NotFound(command.DeliveryId));

        var found = delivery.Status;

        if (delivery.Claim(time.GetUtcNow()).IsFailure)
        {
            // Given up while claiming (the last attempt allowed was abandoned): that is saved too.
            if (delivery.Status != found)
                await deliveries.UpdateAsync(delivery, cancellationToken);

            return delivery.Status;
        }

        try
        {
            await deliveries.UpdateAsync(delivery, cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // Another attempt claimed it first and is sending: this one sends nothing.
            return (await deliveries.FindAsync(command.DeliveryId, cancellationToken))?.Status ?? DeliveryStatus.Sending;
        }

        var sent = await sender.SendAsync(delivery, cancellationToken);
        var recorded = sent.IsSuccess
            ? delivery.MarkDelivered(time.GetUtcNow())
            : delivery.RecordFailure(sent.Error.Description);

        if (recorded.IsFailure)
            return Result.Failure<DeliveryStatus>(recorded.Error);

        await deliveries.UpdateAsync(delivery, cancellationToken);

        return delivery.Status == DeliveryStatus.Queued
            ? Result.Failure<DeliveryStatus>(DeliveryErrors.NotSent(delivery.Id, delivery.Attempts, sent.Error.Description))
            : delivery.Status;
    }
}
