namespace HitlSendReply.Modules.Replies.Application.Abstractions;

public sealed record AuditEntry(
    DateTimeOffset At,
    string Event,
    string? CallId,
    string TicketId,
    string TextHash,
    string? Recipient,
    string? Channel,
    string? Outcome,
    string? Stage,
    string? Reason,
    string? Actor);
