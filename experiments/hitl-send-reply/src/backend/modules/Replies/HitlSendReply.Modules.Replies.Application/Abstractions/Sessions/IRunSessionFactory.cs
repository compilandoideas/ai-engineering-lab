using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Application.Abstractions.Sessions;

/// <summary>Builds the session for a ticket: with a model configured the real agent, otherwise the scripted demo.</summary>
public interface IRunSessionFactory
{
    RunSession Create(Ticket ticket);
}
