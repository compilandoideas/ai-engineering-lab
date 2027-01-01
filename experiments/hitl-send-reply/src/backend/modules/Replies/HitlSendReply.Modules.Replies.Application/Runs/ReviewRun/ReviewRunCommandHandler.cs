using HitlSendReply.Modules.Replies.Application.Services;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Replies.Application.Abstractions.Runs;
using HitlSendReply.Modules.Replies.Application.Abstractions.Agent;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using Microsoft.Extensions.Logging;

namespace HitlSendReply.Modules.Replies.Application.Runs.ReviewRun;

/// <summary>
/// A person's verdict on a pending review. The run says whether it can take it; the agent resumes
/// with it; the run then records where the agent stopped and is saved with the events it raised.
/// </summary>
internal sealed partial class ReviewRunCommandHandler(
    IRunRepository runs,
    IActiveRuns active,
    ILogger<ReviewRunCommandHandler> logger)
    : ICommandHandler<ReviewRunCommand>
{
    [LoggerMessage(Level = LogLevel.Error, Message = "Run {RunId} failed while it continued after review {CallId}")]
    private partial void LogResumeFailed(string runId, string callId, Exception exception);

    public async Task<Result> Handle(ReviewRunCommand command, CancellationToken cancellationToken)
    {
        if (await runs.FindAsync(command.RunId, cancellationToken) is not { } run)
            return Result.Failure(RunErrors.NotFound(command.RunId));

        if (active.Find(run.Id) is not { } running)
            return Result.Failure(ActiveRunErrors.NotActive(run.Id));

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
            return Result.Failure(early.Error);

        await running.Gate.WaitAsync(cancellationToken);

        try
        {
            // The run may have moved on while this caller waited: read it again under the gate.
            run = (await runs.FindAsync(command.RunId, cancellationToken))!;

            if (run.CanReview(command.CallId) is { IsFailure: true } refused)
                return Result.Failure(refused.Error);

            // From here the verdict is applied whole: a reviewer who closes the page, or a request
            // that times out, must not leave the agent stopped half way with the review already taken.
            try
            {
                await running.Session.Agent.ResumeAsync(running.AgentRun!, command.CallId, verdict, CancellationToken.None);
            }
            catch (EditRefusedException edit)
            {
                return Result.Failure(edit.Error);
            }
            catch (Exception failure)
            {
                // The agent broke after the verdict was taken (its model failed, or the run spent its
                // budget): its session cannot continue. The run ends as failed, with what it had sent.
                LogResumeFailed(run.Id.Value, command.CallId, failure);
                await running.FailAsync(run, failure);
                await runs.UpdateAsync(run, CancellationToken.None);

                return Result.Failure(RunErrors.ResumeFailed(run.Id, failure.Message));
            }

            await running.SyncAsync(run, CancellationToken.None);
            await runs.UpdateAsync(run, CancellationToken.None);

            return Result.Success();
        }
        finally
        {
            running.Gate.Release();
        }
    }
}
