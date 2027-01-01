using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace HitlSendReply.Modules.Replies.Infrastructure.Repositories;

/// <summary>What people rejected in one run.</summary>
internal sealed class ReviewHistory(IDbContextFactory<RepliesDbContext> contexts, string runId) : IReviewHistory
{
    public async Task RecordRejectionAsync(ReplyKey key, string reason, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var row = await db.Rejections.FindAsync([runId, key.TicketId.Value, key.TextHash], cancellationToken);

        if (row is null)
            db.Rejections.Add(new RejectionRow { RunId = runId, TicketId = key.TicketId.Value, TextHash = key.TextHash, Reason = reason });
        else
            row.Reason = reason;

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> WasRejectedAsync(ReplyKey key, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await db.Rejections.AnyAsync(
            r => r.RunId == runId && r.TicketId == key.TicketId.Value && r.TextHash == key.TextHash, cancellationToken);
    }

    public async Task<bool> HasRejectionAsync(TicketId ticketId, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        // Both sides in one form: a rejection recorded as "t-1002 " still counts for "T-1002".
        var id = ticketId.Value.Trim().ToUpperInvariant();
        return await db.Rejections.AnyAsync(r => r.RunId == runId && r.TicketId.Trim().ToUpper() == id, cancellationToken);
    }
}
