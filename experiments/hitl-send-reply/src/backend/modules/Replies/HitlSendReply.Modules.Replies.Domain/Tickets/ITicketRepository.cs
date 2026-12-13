namespace HitlSendReply.Modules.Replies.Domain.Tickets;

/// <summary>The tickets a run can reach, by id. Read only: the system of record owns them.</summary>
public interface ITicketRepository
{
    Ticket? Find(string ticketId);
}
