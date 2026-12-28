using System.Collections.Concurrent;
using HitlSendReply.Modules.Orders.PublicApi;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Infrastructure.Repositories;

/// <summary>
/// Tickets for as long as the process lives (no database), starting with the samples. With an order
/// catalog each ticket carries what its customer has there when it is read; without one (a test
/// that needs no Orders module) the samples keep the orders they were written with.
/// </summary>
public sealed class InMemoryTicketDirectory(IOrderCatalog? catalog = null) : ITicketDirectory
{
    private readonly ConcurrentDictionary<(Language Language, TicketId Id), Ticket> _tickets = new(
        SampleTickets.For(Language.En).Concat(SampleTickets.For(Language.Es)).ToDictionary(t => (t.Language, t.Id)));

    public async Task<IReadOnlyList<Ticket>> ForAsync(Language language, CancellationToken cancellationToken = default)
    {
        var tickets = _tickets.Values.Where(t => t.Language == language).OrderBy(t => t.Id.Value, StringComparer.Ordinal).ToList();

        if (catalog is null)
            return tickets;

        string[] addresses = [.. tickets.Select(t => t.CustomerAddress)];
        var names = await catalog.NamesAsync(addresses, cancellationToken);
        var orders = await catalog.ForCustomersAsync(addresses, cancellationToken);
        return [.. tickets.Select(t => t.WithCustomerFrom(names, orders))];
    }

    public Task AddAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        if (!_tickets.TryAdd((ticket.Language, ticket.Id), ticket))
            throw new InvalidOperationException($"Ticket {ticket.Id} already exists.");

        return Task.CompletedTask;
    }
}
