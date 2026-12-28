using HitlSendReply.Common.Application.EventBus;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Notifications.Domain.Deliveries;
using HitlSendReply.Modules.Notifications.IntegrationEvents;

namespace HitlSendReply.Modules.Notifications.Application.Deliveries.SendDelivery;

/// <summary>
/// Tells the other modules the reply was delivered (Replies shows it). Runs while the delivery is
/// saved, so the integration event is stored with it (outbox) or not at all.
/// </summary>
internal sealed class DeliveryDeliveredDomainEventHandler(IEventBus eventBus) : DomainEventHandler<DeliveryDeliveredDomainEvent>
{
    public override Task Handle(DeliveryDeliveredDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        eventBus.PublishAsync(
            new EmailDeliveredIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                domainEvent.DeliveryId.Value,
                domainEvent.RunId,
                domainEvent.TicketId,
                domainEvent.TextHash,
                domainEvent.DeliveredAt),
            cancellationToken);
}
