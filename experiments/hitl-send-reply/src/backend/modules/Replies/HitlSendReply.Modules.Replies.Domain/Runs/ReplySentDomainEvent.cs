using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Domain.Runs;

/// <summary>A reply reached the customer: what was sent, to whom, under which subject and in answer to what.</summary>
public sealed class ReplySentDomainEvent(
    RunId runId,
    TicketId ticketId,
    string textHash,
    string recipient,
    string channel,
    string subject,
    string text,
    Language language,
    string customerMessage) : DomainEvent
{
    public RunId RunId { get; } = runId;

    public TicketId TicketId { get; } = ticketId;

    public string TextHash { get; } = textHash;

    public string Recipient { get; } = recipient;

    public string Channel { get; } = channel;

    public string Subject { get; } = subject;

    public string Text { get; } = text;

    public Language Language { get; } = language;

    /// <summary>The customer's email the reply answers.</summary>
    public string CustomerMessage { get; } = customerMessage;
}
