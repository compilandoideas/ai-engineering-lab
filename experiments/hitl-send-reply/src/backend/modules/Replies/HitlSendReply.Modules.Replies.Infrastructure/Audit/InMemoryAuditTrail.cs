using HitlSendReply.Modules.Replies.Application.Abstractions.Audit;
using HitlSendReply.Modules.Replies.Domain.Runs;

namespace HitlSendReply.Modules.Replies.Infrastructure.Audit;

/// <summary>
/// Without a database a run's audit lives only in its session, which lives as long as the process: a
/// run this process no longer drives has nothing saved to read.
/// </summary>
public sealed class InMemoryAuditTrail : IAuditTrail
{
    public Task<IReadOnlyList<AuditEntry>> ForRunAsync(RunId runId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AuditEntry>>([]);
}
