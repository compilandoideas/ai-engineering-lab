using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Application.Abstractions;

public interface ITicketStore
{
    Ticket? Find(string ticketId);
}
