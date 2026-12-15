using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Domain.Abstractions.Gateway;

/// <summary>Where replies leave for the customer (email today; chat later). Must be idempotent per <see cref="ReplyKey"/>.</summary>
public interface IReplyGateway
{
    Task<IReadOnlyList<SentReply>> SentAsync(CancellationToken cancellationToken = default);

    Task<bool> HasSentAsync(ReplyKey key, CancellationToken cancellationToken = default);

    /// <returns>false when the key was already delivered (nothing is sent twice).</returns>
    Task<bool> TrySendAsync(ReplyKey key, string recipient, Channel channel, string text, CancellationToken cancellationToken = default);
}
