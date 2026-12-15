using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace HitlSendReply.Modules.Replies.Infrastructure.Repositories;

/// <summary>Every ticket of a language, from the seeded table.</summary>
internal sealed class TicketDirectory(IDbContextFactory<RepliesDbContext> contexts) : ITicketDirectory
{
    public async Task<IReadOnlyList<Ticket>> ForAsync(Language language, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await db.Tickets.AsNoTracking().Where(t => t.Language == language).OrderBy(t => t.Id).ToListAsync(cancellationToken);
    }
}
