using HitlSendReply.Modules.Replies.Application.Abstractions.Approval;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace HitlSendReply.Modules.Replies.Infrastructure.Approval;

/// <summary>Who authorized which exact text in one run. The last authorization of a text wins, as in memory.</summary>
internal sealed class ApprovalLedger(IDbContextFactory<RepliesDbContext> contexts, string runId) : IApprovalLedger
{
    public async Task AuthorizeAsync(ReplyKey key, string authorizedBy, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var row = await db.Approvals.FindAsync([runId, key.TicketId, key.TextHash], cancellationToken);
        if (row is null)
        {
            db.Approvals.Add(new ApprovalRow { RunId = runId, TicketId = key.TicketId, TextHash = key.TextHash, AuthorizedBy = authorizedBy });
        }
        else
        {
            row.AuthorizedBy = authorizedBy;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<string?> FindAuthorizerAsync(ReplyKey key, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await db.Approvals
            .Where(a => a.RunId == runId && a.TicketId == key.TicketId && a.TextHash == key.TextHash)
            .Select(a => a.AuthorizedBy)
            .SingleOrDefaultAsync(cancellationToken);
    }
}
