using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Domain.Abstractions.Services;

/// <summary>Finds the ticket an inbound email belongs to.</summary>
public interface ITicketMatcher
{
    /// <returns>Null when neither the sender nor the subject points to a ticket.</returns>
    Task<Ticket?> MatchAsync(string from, string subject, CancellationToken cancellationToken = default);
}
