using HitlSendReply.Modules.Replies.Application.Abstractions.Tickets;
using HitlSendReply.Modules.Replies.Domain.Tickets;


namespace HitlSendReply.Modules.Replies.Infrastructure.InMemory;

public sealed class InMemoryTicketStore(IEnumerable<Ticket> tickets) : ITicketStore
{
    private readonly Dictionary<string, Ticket> _tickets = tickets.ToDictionary(t => t.Id, StringComparer.OrdinalIgnoreCase);

    public Ticket? Find(string ticketId) => _tickets.GetValueOrDefault(ticketId);
}
