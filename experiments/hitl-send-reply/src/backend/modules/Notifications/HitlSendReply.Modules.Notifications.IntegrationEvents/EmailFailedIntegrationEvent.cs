using HitlSendReply.Common.Application.EventBus;

namespace HitlSendReply.Modules.Notifications.IntegrationEvents;

/// <summary>A sent reply could not be delivered: every attempt failed. Keyed by run, ticket and text hash, as the reply.</summary>
public sealed class EmailFailedIntegrationEvent : IntegrationEvent
{
    public EmailFailedIntegrationEvent(
        Guid id,
        DateTime occurredOnUtc,
        Guid deliveryId,
        string runId,
        string ticketId,
        string textHash,
        string error)
        : base(id, occurredOnUtc)
    {
        DeliveryId = deliveryId;
        RunId = runId;
        TicketId = ticketId;
        TextHash = textHash;
        Error = error;
    }

    public Guid DeliveryId { get; init; }

    public string RunId { get; init; }

    public string TicketId { get; init; }

    public string TextHash { get; init; }

    /// <summary>Why the last attempt failed.</summary>
    public string Error { get; init; }
}
