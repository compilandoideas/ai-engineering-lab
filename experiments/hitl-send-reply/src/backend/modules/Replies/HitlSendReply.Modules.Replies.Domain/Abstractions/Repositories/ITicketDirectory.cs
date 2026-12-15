using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;

/// <summary>Every ticket the system of record knows, per language. Used to match an inbound email to its ticket.</summary>
public interface ITicketDirectory
{
    Task<IReadOnlyList<Ticket>> ForAsync(Language language, CancellationToken cancellationToken = default);
}
