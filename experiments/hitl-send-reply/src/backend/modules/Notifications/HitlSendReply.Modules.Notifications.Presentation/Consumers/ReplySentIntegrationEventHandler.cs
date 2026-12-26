using HitlSendReply.Common.Application.EventBus;
using HitlSendReply.Common.Application.Exceptions;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Notifications.Application.Deliveries.QueueDelivery;
using HitlSendReply.Modules.Notifications.Application.Deliveries.SendDelivery;
using HitlSendReply.Modules.Notifications.Domain.Deliveries;
using HitlSendReply.Modules.Replies.IntegrationEvents;

namespace HitlSendReply.Modules.Notifications.Presentation.Consumers;

/// <summary>
/// A reply sent by the Replies module becomes an email: queued first (saved, so its state is known
/// even if the process stops here), then handed to the mail server. A failed attempt throws: the
/// event bus retries the event with a growing pause, the queue step finds the same delivery, and the
/// last attempt leaves it Failed. Only email replies are delivered here.
/// </summary>
internal sealed class ReplySentIntegrationEventHandler(
    ICommandHandler<QueueDeliveryCommand, Guid> queue,
    ICommandHandler<SendDeliveryCommand, DeliveryStatus> send)
    : IntegrationEventHandler<ReplySentIntegrationEvent>
{
    private const string EmailChannel = "Email";

    public override async Task Handle(ReplySentIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        if (integrationEvent.Channel != EmailChannel)
        {
            return;
        }

        var queued = await queue.Handle(
            new QueueDeliveryCommand(
                integrationEvent.RunId,
                integrationEvent.TicketId,
                integrationEvent.TextHash,
                integrationEvent.Recipient,
                integrationEvent.Subject,
                integrationEvent.Text,
                integrationEvent.Language,
                integrationEvent.CustomerMessage),
            cancellationToken);
        if (queued.IsFailure)
        {
            throw new HitlSendReplyException(nameof(QueueDeliveryCommand), queued.Error);
        }

        var sent = await send.Handle(new SendDeliveryCommand(queued.Value), cancellationToken);
        if (sent.IsFailure)
        {
            throw new HitlSendReplyException(nameof(SendDeliveryCommand), sent.Error);
        }
    }
}
