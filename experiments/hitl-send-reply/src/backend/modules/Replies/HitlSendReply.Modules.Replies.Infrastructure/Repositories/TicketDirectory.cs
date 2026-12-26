using HitlSendReply.Common.Application.Orders;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace HitlSendReply.Modules.Replies.Infrastructure.Repositories;

/// <summary>
/// Every ticket of a language from the tickets table, each with the orders its customer has in the
/// order catalog at that moment (one read for all of them).
/// </summary>
internal sealed class TicketDirectory(IDbContextFactory<RepliesDbContext> contexts, IOrderCatalog catalog) : ITicketDirectory
{
    public async Task<IReadOnlyList<Ticket>> ForAsync(Language language, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var tickets = await db.Tickets.AsNoTracking().Where(t => t.Language == language).OrderBy(t => t.Id).ToListAsync(cancellationToken);
        string[] addresses = [.. tickets.Select(t => t.CustomerAddress)];
        var names = await catalog.NamesAsync(addresses, cancellationToken);
        var orders = await catalog.ForCustomersAsync(addresses, cancellationToken);
        return [.. tickets.Select(t => t.WithCustomerFrom(names, orders))];
    }

    public async Task AddAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync(cancellationToken);
    }
}
