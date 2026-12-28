using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Notifications.Domain.Deliveries;

/// <summary>The mail server took the reply for the customer.</summary>
public sealed class DeliveryDeliveredDomainEvent(
    DeliveryId deliveryId,
    string runId,
    string ticketId,
    string textHash,
    DateTimeOffset deliveredAt) : DomainEvent
{
    public DeliveryId DeliveryId { get; } = deliveryId;

    public string RunId { get; } = runId;

    public string TicketId { get; } = ticketId;

    public string TextHash { get; } = textHash;

    public DateTimeOffset DeliveredAt { get; } = deliveredAt;
}
