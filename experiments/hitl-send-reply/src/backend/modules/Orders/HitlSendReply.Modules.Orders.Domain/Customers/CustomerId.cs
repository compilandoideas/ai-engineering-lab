using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Orders.Domain.Customers;

/// <summary>Which customer. Not interchangeable with the id of an order.</summary>
public readonly record struct CustomerId(Guid Value) : IEntityId
{
    public static CustomerId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
