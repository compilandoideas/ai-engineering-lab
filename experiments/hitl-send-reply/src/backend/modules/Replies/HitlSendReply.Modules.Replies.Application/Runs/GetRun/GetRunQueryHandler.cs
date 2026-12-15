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
    public Task<Result<RunDto>> Handle(GetRunQuery query, CancellationToken cancellationToken)
    {
        if (runs.Find(query.RunId) is not { } run)
        {
            return Task.FromResult(Result.Failure<RunDto>(RunErrors.NotFound(query.RunId)));
        }

        return Task.FromResult(active.Find(run.Id) is { } session
            ? Result.Success(run.ToDto(session))
            : Result.Failure<RunDto>(ActiveRunErrors.NotActive(run.Id)));
    }
}
