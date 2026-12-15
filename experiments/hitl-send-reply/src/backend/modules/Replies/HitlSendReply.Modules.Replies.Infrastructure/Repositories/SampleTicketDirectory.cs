using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;

namespace HitlSendReply.Modules.Replies.Infrastructure.Repositories;

public sealed class SampleTicketDirectory : ITicketDirectory
{
    public Task<IReadOnlyList<Ticket>> ForAsync(Language language, CancellationToken cancellationToken = default) =>
        Task.FromResult(SampleTickets.For(language));
}
