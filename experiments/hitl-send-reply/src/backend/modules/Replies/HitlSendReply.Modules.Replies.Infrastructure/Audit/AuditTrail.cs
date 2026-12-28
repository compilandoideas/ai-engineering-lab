using HitlSendReply.Modules.Replies.Application.Abstractions.Audit;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace HitlSendReply.Modules.Replies.Infrastructure.Audit;

/// <summary>Any run's saved audit, read outside the run's scope.</summary>
internal sealed class AuditTrail(IDbContextFactory<RepliesDbContext> contexts) : IAuditTrail
{
    public Task<IReadOnlyList<AuditEntry>> ForRunAsync(RunId runId, CancellationToken cancellationToken = default) =>
        ReadAsync(contexts, runId.Value, cancellationToken);

    internal static async Task<IReadOnlyList<AuditEntry>> ReadAsync(
        IDbContextFactory<RepliesDbContext> contexts,
        string runId,
        CancellationToken cancellationToken)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await db.AuditEntries.AsNoTracking()
            .Where(a => a.RunId == runId)
            .OrderBy(a => a.Id)
            .Select(a => new AuditEntry(a.At, a.Event, a.CallId, a.TicketId, a.TextHash, a.Recipient, a.Channel, a.Outcome, a.Stage, a.Reason, a.Actor))
            .ToListAsync(cancellationToken);
    }
}
