using HitlSendReply.Common.Application.EventBus;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Notifications.Domain.Deliveries;
using HitlSendReply.Modules.Notifications.IntegrationEvents;
using Microsoft.Extensions.Logging;

namespace HitlSendReply.Modules.Notifications.Application.Deliveries.SendDelivery;

/// <summary>Tells the other modules the reply could not be delivered, in the delivery's transaction, and logs it.</summary>
internal sealed partial class DeliveryFailedDomainEventHandler(IEventBus eventBus, ILogger<DeliveryFailedDomainEventHandler> logger)
    : DomainEventHandler<DeliveryFailedDomainEvent>
{
    public override async Task Handle(DeliveryFailedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        LogFailed(domainEvent.RunId, domainEvent.TicketId, domainEvent.Error);

        await eventBus.PublishAsync(
            new EmailFailedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                domainEvent.DeliveryId.Value,
                domainEvent.RunId,
                domainEvent.TicketId,
                domainEvent.TextHash,
                domainEvent.Error),
            cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The reply of run {RunId} on ticket {TicketId} could not be delivered: {Error}")]
    private partial void LogFailed(string runId, string ticketId, string error);
}
