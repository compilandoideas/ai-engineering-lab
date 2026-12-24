using HitlSendReply.Common.Application.EventBus;

namespace HitlSendReply.Modules.Replies.IntegrationEvents;

/// <summary>
/// A reply was approved for a customer (by the policy or by a person) and must reach them. Carries
/// everything a module needs to deliver it: Notifications sends it by email. Idempotent by run,
/// ticket and text hash.
/// </summary>
public sealed class ReplySentIntegrationEvent : IntegrationEvent
{
    public ReplySentIntegrationEvent(
        Guid id,
        DateTime occurredOnUtc,
        string runId,
        string ticketId,
        string textHash,
        string recipient,
        string channel,
        string subject,
        string text,
        string language,
        string? customerMessage = null)
        : base(id, occurredOnUtc)
    {
        RunId = runId;
        TicketId = ticketId;
        TextHash = textHash;
        Recipient = recipient;
        Channel = channel;
        Subject = subject;
        Text = text;
        Language = language;
        CustomerMessage = customerMessage;
    }

    public string RunId { get; init; }

    public string TicketId { get; init; }

    public string TextHash { get; init; }

    public string Recipient { get; init; }

    public string Channel { get; init; }

    /// <summary>The reply's subject: "Re: " and the subject of the customer's email.</summary>
    public string Subject { get; init; }

    /// <summary>The exact text that was approved.</summary>
    public string Text { get; init; }

    /// <summary>
    /// The language of the ticket, as a lowercase code ("en", "es"). An event stored before it existed
    /// carries none: read it as English.
    /// </summary>
    public string Language { get; init; }

    /// <summary>
    /// The customer's email the reply answers, quoted under the reply. An event stored before it
    /// existed carries none: the email then goes without the quote.
    /// </summary>
    public string? CustomerMessage { get; init; }
}
