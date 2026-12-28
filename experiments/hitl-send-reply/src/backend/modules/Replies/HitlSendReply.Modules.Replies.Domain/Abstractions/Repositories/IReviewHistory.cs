using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;

/// <summary>
/// What humans rejected. A rejection changes the risk of the whole ticket: the agent may rewrite
/// toward the reviewer's reason and still be wrong, so the next draft is not auto-sent.
/// </summary>
public interface IReviewHistory
{
    Task RecordRejectionAsync(ReplyKey key, string reason, CancellationToken cancellationToken = default);

    Task<bool> WasRejectedAsync(ReplyKey key, CancellationToken cancellationToken = default);

    Task<bool> HasRejectionAsync(TicketId ticketId, CancellationToken cancellationToken = default);
}
