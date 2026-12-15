using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Runs;

/// <summary>A reply reached the customer: what was sent, to whom and under which subject.</summary>
public sealed class ReplySentDomainEvent(
    string runId,
    string ticketId,
    string textHash,
    string recipient,
    string channel,
    string subject,
    string text) : DomainEvent
{
    public string RunId { get; } = runId;

    public string TicketId { get; } = ticketId;

    public string TextHash { get; } = textHash;

    public string Recipient { get; } = recipient;

    public string Channel { get; } = channel;

    public string Subject { get; } = subject;

    public string Text { get; } = text;
}
