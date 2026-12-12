namespace HitlSendReply.Modules.Replies.Application.Abstractions.Audit;

/// <summary>Append-only record of every decision.</summary>
public interface IAuditLog
{
    IReadOnlyList<AuditEntry> Entries { get; }

    AuditEntry Record(
        string @event, string? callId, string ticketId, string textHash,
        string? recipient = null, string? channel = null, string? outcome = null,
        string? stage = null, string? reason = null, string? actor = null);
}
