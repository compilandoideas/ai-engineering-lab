using System.Collections.Concurrent;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Gateway;

namespace HitlSendReply.Modules.Replies.Infrastructure.Gateway;

/// <summary>
/// Stand-in for the email gateway. Idempotent: the same (ticket, text hash) is delivered once.
/// </summary>
public sealed class InMemoryReplyGateway(TimeProvider clock) : IReplyGateway
{
    private readonly ConcurrentDictionary<ReplyKey, SentReply> _sent = new();

    public Task<IReadOnlyList<SentReply>> SentAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<SentReply>>(_sent.Values.OrderBy(s => s.SentAt).ToList());

    public Task<bool> HasSentAsync(ReplyKey key, CancellationToken cancellationToken = default) =>
        Task.FromResult(_sent.ContainsKey(key));

    public Task<bool> TrySendAsync(ReplyKey key, string recipient, Channel channel, string text, CancellationToken cancellationToken = default) =>
        Task.FromResult(_sent.TryAdd(key, SentReply.Create(key, recipient, channel, text, clock.GetUtcNow())));
}
