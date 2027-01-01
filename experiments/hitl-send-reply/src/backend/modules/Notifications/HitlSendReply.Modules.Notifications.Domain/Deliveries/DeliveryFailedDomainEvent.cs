using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Notifications.Domain.Deliveries;

/// <summary>Every attempt failed: the reply did not reach the customer.</summary>
public sealed class DeliveryFailedDomainEvent(
    DeliveryId deliveryId,
    string runId,
    string ticketId,
    string textHash,
    string error) : DomainEvent
{
    public DeliveryId DeliveryId { get; } = deliveryId;

    public string RunId { get; } = runId;

    public string TicketId { get; } = ticketId;

    public string TextHash { get; } = textHash;

    public string Error { get; } = error;
}
