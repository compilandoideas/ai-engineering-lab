using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;

namespace HitlSendReply.Modules.Replies.Infrastructure.Repositories;

public sealed class SampleTicketDirectory : ITicketDirectory
{
    public IReadOnlyList<Ticket> For(Language language) => SampleTickets.For(language);
}
