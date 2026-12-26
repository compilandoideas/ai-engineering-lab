using FluentValidation;

namespace HitlSendReply.Modules.Orders.Application.Customers.CreateCustomer;

internal sealed class CreateCustomerCommandValidator : AbstractValidator<CreateCustomerCommand>
{
    public CreateCustomerCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(200);
        RuleFor(c => c.Address).NotEmpty().EmailAddress().MaximumLength(320);
        RuleFor(c => c.Language).MaximumLength(10);
    }
}
