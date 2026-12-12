using HitlSendReply.Modules.Replies.Application.Abstractions.Tickets;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Infrastructure.InMemory;

public sealed class SampleTicketDirectory : ITicketDirectory
{
    public IReadOnlyList<Ticket> For(Language language) => SampleTickets.For(language);
}
