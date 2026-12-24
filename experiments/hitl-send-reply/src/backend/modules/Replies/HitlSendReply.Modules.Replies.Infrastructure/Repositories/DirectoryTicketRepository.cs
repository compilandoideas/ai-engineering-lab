using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Infrastructure.Repositories;

/// <summary>The tickets a run can reach when they live in memory: those of its language in the directory.</summary>
internal sealed class DirectoryTicketRepository(ITicketDirectory directory, Language language) : ITicketRepository
{
    public async Task<Ticket?> FindAsync(string ticketId, CancellationToken cancellationToken = default) =>
        (await directory.ForAsync(language, cancellationToken))
            .FirstOrDefault(t => string.Equals(t.Id, ticketId, StringComparison.OrdinalIgnoreCase));
}
