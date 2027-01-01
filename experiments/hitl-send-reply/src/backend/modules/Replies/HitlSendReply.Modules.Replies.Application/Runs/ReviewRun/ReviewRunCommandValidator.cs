using FluentValidation;

namespace HitlSendReply.Modules.Replies.Application.Runs.ReviewRun;

internal sealed class ReviewRunCommandValidator : AbstractValidator<ReviewRunCommand>
{
    internal const int MaxReasonLength = 2000;

    internal const int MaxEditedTextLength = 10_000;

    public ReviewRunCommandValidator()
    {
        RuleFor(c => c.Reason).NotEmpty().When(c => !c.Approved)
            .WithMessage("A rejection needs a reason: the agent reads it to rewrite.");
        RuleFor(c => c.EditedText).Empty().When(c => !c.Approved)
            .WithMessage("An edited text is sent on approval: set approved to true.");

        // What a reviewer types is stored and, for an edit, emailed: each has a size.
        RuleFor(c => c.CallId).MaximumLength(128).WithMessage("callId must be 128 characters or fewer.");
        RuleFor(c => c.Reviewer).MaximumLength(200).WithMessage("reviewer must be 200 characters or fewer.");
        RuleFor(c => c.Reason).MaximumLength(MaxReasonLength).WithMessage($"reason must be {MaxReasonLength} characters or fewer.");
        RuleFor(c => c.EditedText).MaximumLength(MaxEditedTextLength)
            .WithMessage($"editedText must be {MaxEditedTextLength} characters or fewer.");
    }
}
