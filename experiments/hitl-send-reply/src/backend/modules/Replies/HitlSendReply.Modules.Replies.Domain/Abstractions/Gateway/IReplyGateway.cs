using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Domain.Abstractions.Gateway;

/// <summary>Where replies leave for the customer (email today; chat later). Must be idempotent per <see cref="ReplyKey"/>.</summary>
public interface IReplyGateway
{
    IReadOnlyCollection<SentReply> Sent { get; }

    bool HasSent(ReplyKey key);

    /// <returns>false when the key was already delivered (nothing is sent twice).</returns>
    bool TrySend(ReplyKey key, string recipient, Channel channel, string text);
}
