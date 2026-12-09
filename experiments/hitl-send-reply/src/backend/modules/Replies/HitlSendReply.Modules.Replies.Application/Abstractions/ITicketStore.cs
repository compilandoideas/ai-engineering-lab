namespace HitlSendReply.Modules.Replies.Application.Abstractions;

public interface ITicketStore
{
    Ticket? Find(string ticketId);
}
