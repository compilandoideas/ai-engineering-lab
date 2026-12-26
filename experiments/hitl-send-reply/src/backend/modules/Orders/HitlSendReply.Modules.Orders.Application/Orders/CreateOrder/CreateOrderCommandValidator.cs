using FluentValidation;

namespace HitlSendReply.Modules.Orders.Application.Orders.CreateOrder;

/// <summary>The shape of the request. What an order may be (lines, dates, status) is the aggregate's to say.</summary>
internal sealed class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(c => c.CustomerId).NotEmpty();
        RuleFor(c => c.Number).MaximumLength(20);
        RuleFor(c => c.Status).NotEmpty();
        RuleFor(c => c.Lines).NotNull();
        RuleForEach(c => c.Lines).ChildRules(line => line.RuleFor(l => l.Name).MaximumLength(200));
    }
}
