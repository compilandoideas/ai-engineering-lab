using HitlSendReply.Modules.Replies.Domain.Runs;

namespace HitlSendReply.Modules.Replies.Application.Abstractions.Audit;

/// <summary>
/// The audit of any run, read outside the run's own scope: what GET /api/runs shows once the process
/// no longer drives the run (after a restart, for example).
/// </summary>
public interface IAuditTrail
{
    Task<IReadOnlyList<AuditEntry>> ForRunAsync(RunId runId, CancellationToken cancellationToken = default);
}
