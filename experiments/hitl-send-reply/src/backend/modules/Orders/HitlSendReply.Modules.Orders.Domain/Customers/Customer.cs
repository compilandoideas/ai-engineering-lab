using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Orders.Domain.Customers;

/// <summary>
/// Someone who buys and writes to support. The address is where support answers (an email, or a chat
/// session), unique among customers; the language is the one replies are written in.
/// </summary>
public sealed class Customer : AggregateRoot<Guid>
{
    public const string DefaultLanguage = "en";

    private static readonly string[] Languages = ["en", "es"];

    // For EF Core: a customer is created through Create and rebuilt from the database.
    private Customer()
    {
    }

    public string Name { get; private set; } = "";

    public string Address { get; private set; } = "";

    /// <summary>A lowercase code: "en" or "es".</summary>
    public string Language { get; private set; } = DefaultLanguage;

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>A new customer. Raises CustomerCreated, which opens their support ticket.</summary>
    public static Result<Customer> Create(Guid id, string name, string address, string? language, DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<Customer>(CustomerErrors.NameRequired);
        }

        if (string.IsNullOrWhiteSpace(address))
        {
            return Result.Failure<Customer>(CustomerErrors.AddressRequired);
        }

        var code = string.IsNullOrWhiteSpace(language) ? DefaultLanguage : language.Trim().ToLowerInvariant();
        if (!Languages.Contains(code))
        {
            return Result.Failure<Customer>(CustomerErrors.UnknownLanguage(code));
        }

        var customer = new Customer
        {
            Id = id,
            Name = name.Trim(),
            Address = address.Trim().ToLowerInvariant(),
            Language = code,
            CreatedAt = createdAt,
        };
        customer.RaiseDomainEvent(new CustomerCreatedDomainEvent(customer.Id, customer.Name, customer.Address, customer.Language));

        return customer;
    }
}
