using FluentValidation;

namespace HitlSendReply.Modules.Replies.Application.Runs.ReceiveInboundEmail;

internal sealed class ReceiveInboundEmailCommandValidator : AbstractValidator<ReceiveInboundEmailCommand>
{
    public ReceiveInboundEmailCommandValidator()
    {
        RuleFor(c => c.EmailId).NotEmpty().WithMessage("emailId is required.");
        RuleFor(c => c.From).NotEmpty().WithMessage("from is required.");
        RuleFor(c => c.Subject).MaximumLength(500).WithMessage("subject must be 500 characters or fewer.");
    }
}
