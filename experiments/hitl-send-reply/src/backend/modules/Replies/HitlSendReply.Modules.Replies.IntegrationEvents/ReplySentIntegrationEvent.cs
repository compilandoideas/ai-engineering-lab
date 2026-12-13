using HitlSendReply.Common.Application.EventBus;

namespace HitlSendReply.Modules.Replies.IntegrationEvents;

/// <summary>A reply reached a customer. For a module that keeps the ticket's history or notifies someone.</summary>
public sealed class ReplySentIntegrationEvent : IntegrationEvent
{
    public ReplySentIntegrationEvent(
        Guid id,
        DateTime occurredOnUtc,
        string runId,
        string ticketId,
        string recipient,
        string channel,
        string textHash)
        : base(id, occurredOnUtc)
    {
        RunId = runId;
        TicketId = ticketId;
        Recipient = recipient;
        Channel = channel;
        TextHash = textHash;
    }

    public string RunId { get; init; }

    public string TicketId { get; init; }

    public string Recipient { get; init; }

    public string Channel { get; init; }

    public string TextHash { get; init; }
}
