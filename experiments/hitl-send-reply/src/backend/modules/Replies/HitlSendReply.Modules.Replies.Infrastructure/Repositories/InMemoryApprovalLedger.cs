using System.Collections.Concurrent;
using HitlSendReply.Modules.Replies.Application.Abstractions.Approval;
using HitlSendReply.Modules.Replies.Domain.Publishing;

namespace HitlSendReply.Modules.Replies.Infrastructure.Repositories;

public sealed class InMemoryApprovalLedger : IApprovalLedger
{
    private readonly ConcurrentDictionary<ReplyKey, string> _authorizations = new();

    public void Authorize(ReplyKey key, string authorizedBy) => _authorizations[key] = authorizedBy;

    public bool TryGetAuthorizer(ReplyKey key, out string authorizedBy) =>
        _authorizations.TryGetValue(key, out authorizedBy!);
}
