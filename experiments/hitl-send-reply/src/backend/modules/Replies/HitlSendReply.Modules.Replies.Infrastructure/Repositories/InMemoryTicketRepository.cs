using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;


namespace HitlSendReply.Modules.Replies.Infrastructure.Repositories;

public sealed class InMemoryTicketRepository(IEnumerable<Ticket> tickets) : ITicketRepository
{
    private readonly Dictionary<string, Ticket> _tickets = tickets.ToDictionary(t => t.Id, StringComparer.OrdinalIgnoreCase);

    public Task<Ticket?> FindAsync(string ticketId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_tickets.GetValueOrDefault(ticketId));
}
