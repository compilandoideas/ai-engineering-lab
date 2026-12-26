using FluentValidation;

namespace HitlSendReply.Modules.Orders.Application.Orders.ChangeOrderStatus;

/// <summary>The shape of the request. Which dates a status needs is the aggregate's to say.</summary>
internal sealed class ChangeOrderStatusCommandValidator : AbstractValidator<ChangeOrderStatusCommand>
{
    public ChangeOrderStatusCommandValidator()
    {
        RuleFor(c => c.OrderId).NotEmpty();
        RuleFor(c => c.Status).NotEmpty();
    }
}
