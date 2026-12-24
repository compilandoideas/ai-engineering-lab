using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Tickets;

/// <summary>
/// The order facts a reply is allowed to state, with its products. Only these can be verified.
/// A copy of what the system of record (the Orders module) says, read when the ticket is loaded.
/// </summary>
public sealed class Order : Entity<string>
{
    private Order(
        string id,
        OrderStatus status,
        DateOnly? shippedOn,
        DateOnly? estimatedDelivery,
        decimal total,
        string currency,
        IReadOnlyList<OrderLine> lines)
        : base(id)
    {
        Status = status;
        ShippedOn = shippedOn;
        EstimatedDelivery = estimatedDelivery;
        Total = total;
        Currency = currency;
        Lines = lines;
    }

    public OrderStatus Status { get; }

    public DateOnly? ShippedOn { get; }

    public DateOnly? EstimatedDelivery { get; }

    public decimal Total { get; }

    public string Currency { get; }

    public IReadOnlyList<OrderLine> Lines { get; }

    public static Order Create(
        string id,
        OrderStatus status,
        DateOnly? shippedOn,
        DateOnly? estimatedDelivery,
        decimal total,
        string currency,
        IEnumerable<OrderLine>? lines = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);

        return new Order(id, status, shippedOn, estimatedDelivery, total, currency, [.. lines ?? []]);
    }
}
