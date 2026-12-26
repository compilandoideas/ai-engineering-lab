using FluentValidation;

namespace HitlSendReply.Modules.Orders.Application.Customers.CreateCustomer;

internal sealed class CreateCustomerCommandValidator : AbstractValidator<CreateCustomerCommand>
{
    public CreateCustomerCommandValidator()
    {
        // A name ends up in the agent's prompt and in the greeting of a reply: one line of plain text.
        RuleFor(c => c.Name)
            .NotEmpty()
            .MaximumLength(200)
            .Must(name => name is null || !name.Any(char.IsControl))
            .WithMessage("A name cannot have line breaks or control characters.");
        RuleFor(c => c.Address).NotEmpty().EmailAddress().MaximumLength(320);
        RuleFor(c => c.Language).MaximumLength(10);
    }
}
