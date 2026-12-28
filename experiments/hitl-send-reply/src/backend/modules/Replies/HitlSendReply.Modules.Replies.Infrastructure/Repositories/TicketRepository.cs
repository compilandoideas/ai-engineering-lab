using HitlSendReply.Modules.Orders.PublicApi;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace HitlSendReply.Modules.Replies.Infrastructure.Repositories;

/// <summary>
/// The tickets a run can reach: those of the run's language, by id (case does not matter), each with
/// the orders its customer has in the order catalog when it is read.
/// </summary>
internal sealed class TicketRepository(IDbContextFactory<RepliesDbContext> contexts, IOrderCatalog catalog, Language language) : ITicketRepository
{
    public async Task<Ticket?> FindAsync(TicketId ticketId, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        // The id is stored through a converter: the cast reads the column as the text it is.
        var id = ticketId.Value.Trim().ToUpperInvariant();
        var ticket = await db.Tickets.AsNoTracking()
            .SingleOrDefaultAsync(t => t.Language == language && ((string)(object)t.Id).ToUpper() == id, cancellationToken);

        if (ticket is null)
            return null;

        var names = await catalog.NamesAsync([ticket.CustomerAddress], cancellationToken);
        var orders = await catalog.ForCustomerAsync(ticket.CustomerAddress, cancellationToken);
        return ticket.WithCustomer(names.GetValueOrDefault(ticket.CustomerAddress), orders.ToOrders());
    }
}
