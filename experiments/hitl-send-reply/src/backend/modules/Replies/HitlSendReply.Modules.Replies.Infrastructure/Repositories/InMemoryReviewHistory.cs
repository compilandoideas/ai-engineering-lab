using HitlSendReply.Modules.Replies.Domain.Tickets;
using System.Collections.Concurrent;
using HitlSendReply.Modules.Replies.Application.Abstractions.Approval;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;

namespace HitlSendReply.Modules.Replies.Infrastructure.Repositories;

public sealed class InMemoryReviewHistory : IReviewHistory
{
    private readonly ConcurrentDictionary<ReplyKey, string> _rejected = new();

    public Task RecordRejectionAsync(ReplyKey key, string reason, CancellationToken cancellationToken = default)
    {
        _rejected[key] = reason;
        return Task.CompletedTask;
    }

    public Task<bool> WasRejectedAsync(ReplyKey key, CancellationToken cancellationToken = default) =>
        Task.FromResult(_rejected.ContainsKey(key));

    public Task<bool> HasRejectionAsync(TicketId ticketId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_rejected.Keys.Any(k => k.TicketId.Matches(ticketId)));
}
