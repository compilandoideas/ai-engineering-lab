using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Application.Abstractions.Audit;

/// <summary>Append-only record of every decision.</summary>
public interface IAuditLog
{
    Task<IReadOnlyList<AuditEntry>> EntriesAsync(CancellationToken cancellationToken = default);

    Task<AuditEntry> RecordAsync(
        string @event,
        string? callId,
        TicketId ticketId,
        string textHash,
        string? recipient = null,
        string? channel = null,
        string? outcome = null,
        string? stage = null,
        string? reason = null,
        string? actor = null,
        CancellationToken cancellationToken = default);
}
