namespace HitlSendReply.Contracts.Replies.Runs;

public sealed record SentReplyDto(
    string TicketId,
    string Recipient,
    string Channel,
    string Text,
    string TextHash,
    DateTimeOffset SentAt);
