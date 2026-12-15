using HitlSendReply.Common.Application.EventBus;

namespace HitlSendReply.Modules.Notifications.IntegrationEvents;

/// <summary>A sent reply reached the mail server for the customer. Keyed by run, ticket and text hash, as the reply.</summary>
public sealed class EmailDeliveredIntegrationEvent : IntegrationEvent
{
    public EmailDeliveredIntegrationEvent(
        Guid id,
        DateTime occurredOnUtc,
        Guid deliveryId,
        string runId,
        string ticketId,
        string textHash,
        DateTimeOffset deliveredAt)
        : base(id, occurredOnUtc)
    {
        DeliveryId = deliveryId;
        RunId = runId;
        TicketId = ticketId;
        TextHash = textHash;
        DeliveredAt = deliveredAt;
    }

    public Guid DeliveryId { get; init; }

    public string RunId { get; init; }

    public string TicketId { get; init; }

    public string TextHash { get; init; }

    public DateTimeOffset DeliveredAt { get; init; }
}
