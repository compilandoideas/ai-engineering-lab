using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Application.Abstractions.Tickets;

/// <summary>Every ticket the system of record knows, per language. Used to match an inbound email to its ticket.</summary>
public interface ITicketDirectory
{
    IReadOnlyList<Ticket> For(Language language);
}
