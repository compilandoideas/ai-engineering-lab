using FluentValidation;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Contracts.Replies;
using HitlSendReply.Modules.Replies.Application.Publishing;
using HitlSendReply.Modules.Replies.Domain.Publishing;

namespace HitlSendReply.Modules.Replies.Application.Runs;

/// <summary>A person's verdict on one pending review: approve, approve an edited text, or reject with a reason.</summary>
public sealed record ReviewRunCommand(string RunId, string CallId, bool Approved, string? Reason, string? EditedText, string? Reviewer)
    : ICommand<RunDto>;

internal sealed class ReviewRunCommandValidator : AbstractValidator<ReviewRunCommand>
{
    public ReviewRunCommandValidator()
    {
        RuleFor(c => c.Reason).NotEmpty().When(c => !c.Approved)
            .WithMessage("A rejection needs a reason: the agent reads it to rewrite.");
        RuleFor(c => c.EditedText).Empty().When(c => !c.Approved)
            .WithMessage("An edited text is sent on approval: set approved to true.");
    }
}

internal sealed class ReviewRunCommandHandler(RunStore runs) : ICommandHandler<ReviewRunCommand, RunDto>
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
        if (entry.Run is null)
        {
            return Result.Failure<RunDto>(RunErrors.Starting(entry.Error));
        }

        await entry.Gate.WaitAsync(cancellationToken);
        try
        {
            if (entry.Run is not { } run || run.PendingReviews.All(p => p.CallId != command.CallId))
            {
                return Result.Failure<RunDto>(RunErrors.NoPendingReview(command.CallId));
            }

            await entry.Session.Agent.ResumeAsync(run, command.CallId, verdict, cancellationToken);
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
