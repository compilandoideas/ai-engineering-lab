using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Contracts.Replies.Runs;
using HitlSendReply.Modules.Replies.Application.Abstractions.Runs;
using HitlSendReply.Modules.Replies.Application.Services;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Runs;

namespace HitlSendReply.Modules.Replies.Application.Runs.GetRun;

/// <summary>The run as the inbox shows it; commands answer with no body, as in Evently.</summary>
internal sealed class GetRunQueryHandler(IRunRepository runs, IActiveRuns active) : IQueryHandler<GetRunQuery, RunDto>
{
    public async Task<Result<RunDto>> Handle(GetRunQuery query, CancellationToken cancellationToken)
    {
        if (await runs.FindAsync(query.RunId, cancellationToken) is not { } run)
        {
            return Result.Failure<RunDto>(RunErrors.NotFound(query.RunId));
        }

        if (active.Find(run.Id) is not { } session)
        {
            return Result.Failure<RunDto>(ActiveRunErrors.NotActive(run.Id));
        }

        return run.ToDto(session, await session.Session.Audit.EntriesAsync(cancellationToken));
    }
}
