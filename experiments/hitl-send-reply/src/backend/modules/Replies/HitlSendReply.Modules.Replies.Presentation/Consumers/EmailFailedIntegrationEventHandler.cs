using HitlSendReply.Common.Application.EventBus;
using HitlSendReply.Common.Application.Exceptions;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Notifications.IntegrationEvents;
using HitlSendReply.Modules.Replies.Application.Runs.MarkDelivery;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Presentation.Consumers;

/// <summary>
/// Every attempt to deliver a reply failed: the run shows it as failed, with the reason. A failure to record it throws, so the event bus retries.
/// </summary>
internal sealed class EmailFailedIntegrationEventHandler(ICommandHandler<MarkDeliveryCommand> markDelivery)
    : IntegrationEventHandler<EmailFailedIntegrationEvent>
{
    public override async Task Handle(EmailFailedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        var marked = await markDelivery.Handle(
            new MarkDeliveryCommand(
                new RunId(integrationEvent.RunId),
                new TicketId(integrationEvent.TicketId),
                integrationEvent.TextHash,
                Delivered: false,
                Error: integrationEvent.Error),
            cancellationToken);

        if (marked.IsFailure)
            throw new HitlSendReplyException(nameof(MarkDeliveryCommand), marked.Error);
    }
}
