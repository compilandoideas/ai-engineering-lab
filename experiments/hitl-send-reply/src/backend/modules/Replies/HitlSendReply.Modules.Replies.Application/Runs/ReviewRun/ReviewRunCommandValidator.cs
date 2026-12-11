using FluentValidation;

namespace HitlSendReply.Modules.Replies.Application.Runs.ReviewRun;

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
