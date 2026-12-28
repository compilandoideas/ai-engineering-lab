using HitlSendReply.Modules.Replies.Application.Abstractions.Audit;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace HitlSendReply.Modules.Replies.Infrastructure.Audit;

/// <summary>One run's audit in Postgres, append only, in the order it was recorded.</summary>
internal sealed class AuditLog(IDbContextFactory<RepliesDbContext> contexts, string runId, TimeProvider clock) : IAuditLog
{
    public Task<IReadOnlyList<AuditEntry>> EntriesAsync(CancellationToken cancellationToken = default) =>
        AuditTrail.ReadAsync(contexts, runId, cancellationToken);

    public async Task<AuditEntry> RecordAsync(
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
        CancellationToken cancellationToken = default)
    {
        var entry = new AuditEntry(clock.GetUtcNow(), @event, callId, ticketId.Value, textHash, recipient, channel, outcome, stage, reason, actor);
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        db.AuditEntries.Add(new AuditEntryRow
        {
            RunId = runId,
            At = entry.At,
            Event = entry.Event,
            CallId = entry.CallId,
            TicketId = entry.TicketId,
            TextHash = entry.TextHash,
            Recipient = entry.Recipient,
            Channel = entry.Channel,
            Outcome = entry.Outcome,
            Stage = entry.Stage,
            Reason = entry.Reason,
            Actor = entry.Actor,
        });
        await db.SaveChangesAsync(cancellationToken);
        return entry;
    }
}
