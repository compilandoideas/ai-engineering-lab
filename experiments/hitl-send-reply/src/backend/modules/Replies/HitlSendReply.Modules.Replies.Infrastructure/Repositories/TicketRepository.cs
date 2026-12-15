using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace HitlSendReply.Modules.Replies.Infrastructure.Repositories;

/// <summary>The tickets a run can reach: those of the run's language, by id (case does not matter).</summary>
internal sealed class TicketRepository(IDbContextFactory<RepliesDbContext> contexts, Language language) : ITicketRepository
{
    public async Task<Ticket?> FindAsync(string ticketId, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var id = ticketId.ToUpperInvariant();
        return await db.Tickets.AsNoTracking()
            .SingleOrDefaultAsync(t => t.Language == language && t.Id.ToUpper() == id, cancellationToken);
    }
}
