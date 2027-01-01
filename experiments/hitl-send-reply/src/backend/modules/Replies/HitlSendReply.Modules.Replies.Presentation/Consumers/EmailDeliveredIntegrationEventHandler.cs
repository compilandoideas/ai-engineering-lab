using HitlSendReply.Common.Application.EventBus;
using HitlSendReply.Common.Application.Exceptions;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Notifications.IntegrationEvents;
using HitlSendReply.Modules.Replies.Application.Runs.MarkDelivery;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Presentation.Consumers;

/// <summary>
/// The email with a reply reached the mail server: the run shows the reply as delivered. A failure to record it throws, so the event bus retries.
/// </summary>
internal sealed class EmailDeliveredIntegrationEventHandler(ICommandHandler<MarkDeliveryCommand> markDelivery)
    : IntegrationEventHandler<EmailDeliveredIntegrationEvent>
{
    public override async Task Handle(EmailDeliveredIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        var marked = await markDelivery.Handle(
            new MarkDeliveryCommand(
                new RunId(integrationEvent.RunId),
                new TicketId(integrationEvent.TicketId),
                integrationEvent.TextHash,
                Delivered: true),
            cancellationToken);

        if (marked.IsFailure)
            throw new HitlSendReplyException(nameof(MarkDeliveryCommand), marked.Error);
    }
}
