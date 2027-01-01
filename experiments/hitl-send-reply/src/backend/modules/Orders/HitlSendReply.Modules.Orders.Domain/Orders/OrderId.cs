using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Orders.Domain.Orders;

/// <summary>Which order. Not interchangeable with the id of a customer.</summary>
public readonly record struct OrderId(Guid Value) : IEntityId
{
    public static OrderId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
