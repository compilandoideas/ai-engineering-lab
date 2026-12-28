using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Orders.Domain.Customers;

public static class CustomerErrors
{
    public static readonly Error NameRequired =
        Error.Problem("Customers.NameRequired", "A customer needs a name.");

    public static readonly Error AddressRequired =
        Error.Problem("Customers.AddressRequired", "A customer needs an address to be answered at.");

    public static Error NotFound(CustomerId customerId) =>
        Error.NotFound("Customers.NotFound", $"Customer '{customerId}' does not exist.");

    // No address in the text: errors end up in logs, and an address is personal data.
    public static readonly Error AddressTaken =
        Error.Conflict("Customers.AddressTaken", "Another customer already uses this address.");

    public static Error UnknownLanguage(string language) =>
        Error.Problem("Customers.UnknownLanguage", $"Language '{language}' is not supported. Use 'en' or 'es'.");
}
