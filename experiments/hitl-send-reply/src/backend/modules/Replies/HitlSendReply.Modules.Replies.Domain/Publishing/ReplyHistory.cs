namespace HitlSendReply.Modules.Replies.Domain.Publishing;

/// <summary>What is known about earlier replies when a text is checked.</summary>
/// <param name="AlreadySent">This exact text was already sent on the ticket.</param>
/// <param name="TextRejected">A reviewer already rejected this exact text.</param>
/// <param name="TicketHasRejection">A reviewer rejected some earlier draft on the ticket.</param>
public sealed record ReplyHistory(bool AlreadySent, bool TextRejected, bool TicketHasRejection);
