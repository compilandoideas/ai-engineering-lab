using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Contracts.Replies.Runs;
using HitlSendReply.Modules.Replies.Application.Abstractions.Runs;
using HitlSendReply.Modules.Replies.Application.Abstractions.Agent;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;

namespace HitlSendReply.Modules.Replies.Application.Runs.ReviewRun;

/// <summary>
/// A person's verdict on a pending review. The run says whether it can take it; the agent resumes
/// with it; the run then records the verdict and where the agent stopped, and its events are dispatched.
/// </summary>
internal sealed class ReviewRunCommandHandler(IRunRepository runs, IActiveRuns active, IDomainEventDispatcher events) : ICommandHandler<ReviewRunCommand, RunDto>
{
    public async Task<Result<RunDto>> Handle(ReviewRunCommand command, CancellationToken cancellationToken)
    {
        if (runs.Find(command.RunId) is not { } run)
        {
            return Result.Failure<RunDto>(RunErrors.NotFound(command.RunId));
        }

        if (active.Find(run.Id) is not { } running)
        {
            return Result.Failure<RunDto>(ActiveRunErrors.NotActive(run.Id));
        }

        var reviewer = string.IsNullOrWhiteSpace(command.Reviewer) ? "reviewer" : command.Reviewer;
        var edited = string.IsNullOrWhiteSpace(command.EditedText) ? null : command.EditedText.Trim();
        var verdict = (command.Approved, edited) switch
        {
            (true, not null) => HumanVerdict.Edit(reviewer, edited),
            (true, null) => HumanVerdict.Approve(reviewer),
            _ => HumanVerdict.Reject(reviewer, command.Reason!),
        };

        // A run still starting holds the gate while the agent drafts: answer now instead of waiting.
        // Checked again under the gate, where another reviewer may have taken the review meanwhile.
        if (run.CanReview(command.CallId) is { IsFailure: true } early)
        {
            return Result.Failure<RunDto>(early.Error);
        }

        await running.Gate.WaitAsync(cancellationToken);
        try
        {
            if (run.CanReview(command.CallId) is { IsFailure: true } refused)
            {
                return Result.Failure<RunDto>(refused.Error);
            }

            await running.Session.Agent.ResumeAsync(running.AgentRun!, command.CallId, verdict, cancellationToken);
            run.RecordVerdict(command.CallId, verdict);
            running.Sync(run);
            await events.DispatchAsync(run, cancellationToken);
            return RunMapper.ToDto(run, running);
        }
        catch (EditRefusedException refused)
        {
            return Result.Failure<RunDto>(refused.Error);
        }
        finally
        {
            running.Gate.Release();
        }
    }
}
