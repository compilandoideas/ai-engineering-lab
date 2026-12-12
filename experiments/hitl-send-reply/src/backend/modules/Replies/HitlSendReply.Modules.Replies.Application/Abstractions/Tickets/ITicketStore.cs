using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Application.Abstractions.Tickets;

public interface ITicketStore
{
    Ticket? Find(string ticketId);
}
