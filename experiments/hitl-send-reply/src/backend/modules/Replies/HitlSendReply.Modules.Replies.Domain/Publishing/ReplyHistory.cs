using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Publishing;

/// <summary>What is known about earlier replies when a text is checked.</summary>
public sealed class ReplyHistory : ValueObject
{
    private ReplyHistory(bool alreadySent, bool textRejected, bool ticketHasRejection)
    {
        AlreadySent = alreadySent;
        TextRejected = textRejected;
        TicketHasRejection = ticketHasRejection;
    }

    /// <summary>This exact text was already sent on the ticket.</summary>
    public bool AlreadySent { get; }

    /// <summary>A reviewer already rejected this exact text.</summary>
    public bool TextRejected { get; }

    /// <summary>A reviewer rejected some earlier draft on the ticket.</summary>
    public bool TicketHasRejection { get; }

    public static ReplyHistory Create(bool alreadySent, bool textRejected, bool ticketHasRejection) =>
        new(alreadySent, textRejected, ticketHasRejection);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return AlreadySent;
        yield return TextRejected;
        yield return TicketHasRejection;
    }
}
