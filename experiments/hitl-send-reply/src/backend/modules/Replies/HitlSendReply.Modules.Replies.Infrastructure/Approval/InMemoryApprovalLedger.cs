using System.Collections.Concurrent;
using HitlSendReply.Modules.Replies.Application.Abstractions.Approval;
using HitlSendReply.Modules.Replies.Domain.Publishing;

namespace HitlSendReply.Modules.Replies.Infrastructure.Approval;

public sealed class InMemoryApprovalLedger : IApprovalLedger
{
    private readonly ConcurrentDictionary<ReplyKey, string> _authorizations = new();

    public Task AuthorizeAsync(ReplyKey key, string authorizedBy, CancellationToken cancellationToken = default)
    {
        _authorizations[key] = authorizedBy;
        return Task.CompletedTask;
    }

    public Task<string?> FindAuthorizerAsync(ReplyKey key, CancellationToken cancellationToken = default) =>
        Task.FromResult(_authorizations.GetValueOrDefault(key));
}
