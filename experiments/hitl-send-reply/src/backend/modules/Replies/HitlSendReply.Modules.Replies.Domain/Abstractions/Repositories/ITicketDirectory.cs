using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;

/// <summary>
/// Every ticket the system of record knows, per language, each with its customer's orders. Used to
/// match an inbound email to its ticket, and to open the ticket of a new customer.
/// </summary>
public interface ITicketDirectory
{
    Task<IReadOnlyList<Ticket>> ForAsync(Language language, CancellationToken cancellationToken = default);

    Task AddAsync(Ticket ticket, CancellationToken cancellationToken = default);
}
