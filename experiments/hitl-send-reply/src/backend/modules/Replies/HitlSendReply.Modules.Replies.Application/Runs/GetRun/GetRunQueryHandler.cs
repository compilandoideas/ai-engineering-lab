using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Contracts.Replies.Runs;
using HitlSendReply.Modules.Replies.Application.Abstractions.Runs;
using HitlSendReply.Modules.Replies.Application.Abstractions.Audit;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Runs;

namespace HitlSendReply.Modules.Replies.Application.Runs.GetRun;

/// <summary>
/// The run as the inbox shows it, from the database, whether or not this process still drives it.
/// Commands answer with no body, as in Evently.
/// </summary>
internal sealed class GetRunQueryHandler(IRunRepository runs, IActiveRuns active, IAuditTrail trail)
    : IQueryHandler<GetRunQuery, RunDto>
{
    public async Task<Result<RunDto>> Handle(GetRunQuery query, CancellationToken cancellationToken)
    {
        if (await runs.FindAsync(query.RunId, cancellationToken) is not { } run)
        {
            return Result.Failure<RunDto>(RunErrors.NotFound(query.RunId));
        }

        // The process that drives the run holds its audit; once it is gone, the saved audit is read.
        var audit = active.Find(run.Id) is { } session
            ? await session.Session.Audit.EntriesAsync(cancellationToken)
            : await trail.ForRunAsync(run.Id, cancellationToken);

        return run.ToDto(audit);
    }
}
