using FluentValidation;

namespace HitlSendReply.Modules.Notifications.Application.Deliveries.QueueDelivery;

internal sealed class QueueDeliveryCommandValidator : AbstractValidator<QueueDeliveryCommand>
{
    public QueueDeliveryCommandValidator()
    {
        RuleFor(c => c.RunId).NotEmpty();
        RuleFor(c => c.TicketId).NotEmpty();
        RuleFor(c => c.TextHash).NotEmpty();
        RuleFor(c => c.Recipient).NotEmpty().EmailAddress();
        RuleFor(c => c.Subject).MaximumLength(500);
        RuleFor(c => c.Language).MaximumLength(10);
    }
}
