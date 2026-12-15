using HitlSendReply.Modules.Replies.Application.Services;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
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
internal sealed class ReviewRunCommandHandler(IRunRepository runs, IActiveRuns active, IDomainEventDispatcher events) : ICommandHandler<ReviewRunCommand>
{
    public async Task<Result> Handle(ReviewRunCommand command, CancellationToken cancellationToken)
    {
        if (await runs.FindAsync(command.RunId, cancellationToken) is not { } run)
        {
            return Result.Failure(RunErrors.NotFound(command.RunId));
        }

        if (active.Find(run.Id) is not { } running)
        {
            return Result.Failure(ActiveRunErrors.NotActive(run.Id));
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
            return Result.Failure(early.Error);
        }

        await running.Gate.WaitAsync(cancellationToken);
        try
        {
            // The run may have moved on while this caller waited: read it again under the gate.
            run = (await runs.FindAsync(command.RunId, cancellationToken))!;
            if (run.CanReview(command.CallId) is { IsFailure: true } refused)
            {
                return Result.Failure(refused.Error);
            }

            await running.Session.Agent.ResumeAsync(running.AgentRun!, command.CallId, verdict, cancellationToken);
            run.RecordVerdict(command.CallId, verdict);
            await running.SyncAsync(run, cancellationToken);
            await runs.UpdateAsync(run, cancellationToken);
            await events.DispatchAsync(run, cancellationToken);
            return Result.Success();
        }
        catch (EditRefusedException refused)
        {
            return Result.Failure(refused.Error);
        }
        finally
        {
            running.Gate.Release();
        }
    }
}
