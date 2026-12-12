using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Contracts.Replies;
using HitlSendReply.Modules.Replies.Application.Publishing;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Runs;

namespace HitlSendReply.Modules.Replies.Application.Runs.ReviewRun;

/// <summary>
/// A person's verdict on a pending review. The run says whether it can take it; the agent resumes
/// with it; the run then records the verdict and where the agent stopped, and its events are dispatched.
/// </summary>
internal sealed class ReviewRunCommandHandler(RunStore runs, IDomainEventDispatcher events) : ICommandHandler<ReviewRunCommand, RunDto>
{
    public async Task<Result<RunDto>> Handle(ReviewRunCommand command, CancellationToken cancellationToken)
    {
        if (runs.Find(command.RunId) is not { } entry)
        {
            return Result.Failure<RunDto>(RunErrors.NotFound(command.RunId));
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
        if (entry.Run.CanReview(command.CallId) is { IsFailure: true } early)
        {
            return Result.Failure<RunDto>(early.Error);
        }

        await entry.Gate.WaitAsync(cancellationToken);
        try
        {
            if (entry.Run.CanReview(command.CallId) is { IsFailure: true } refused)
            {
                return Result.Failure<RunDto>(refused.Error);
            }

            await entry.Session.Agent.ResumeAsync(entry.AgentRun!, command.CallId, verdict, cancellationToken);
            entry.Run.RecordVerdict(command.CallId, verdict);
            entry.Sync();
            await events.DispatchAsync(entry.Run, cancellationToken);
            return RunMapper.ToDto(entry);
        }
        catch (EditRefusedException refused)
        {
            return Result.Failure<RunDto>(RunErrors.EditRefused(refused.Decision));
        }
        finally
        {
            entry.Gate.Release();
        }
    }
}
