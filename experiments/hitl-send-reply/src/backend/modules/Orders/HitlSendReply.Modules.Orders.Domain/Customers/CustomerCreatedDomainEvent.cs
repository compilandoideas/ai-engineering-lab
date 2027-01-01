using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Orders.Domain.Customers;

/// <summary>A customer exists from now on.</summary>
public sealed class CustomerCreatedDomainEvent(
    CustomerId customerId,
    string name,
    string address,
    string language) : DomainEvent
{
    public CustomerId CustomerId { get; } = customerId;

    public string Name { get; } = name;

    public string Address { get; } = address;

    public string Language { get; } = language;
}
