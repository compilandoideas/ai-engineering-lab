using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Tickets;

/// <summary>The order facts a reply is allowed to state. Only these can be verified.</summary>
public sealed class Order : Entity<string>
{
    // For EF Core: rebuilt from the database.
    private Order()
    {
    }

    private Order(string id, OrderStatus status, DateOnly? shippedOn, DateOnly? estimatedDelivery, decimal total, string currency)
        : base(id)
    {
        Status = status;
        ShippedOn = shippedOn;
        EstimatedDelivery = estimatedDelivery;
        Total = total;
        Currency = currency;
    }

    public OrderStatus Status { get; private set; }

    public DateOnly? ShippedOn { get; private set; }

    public DateOnly? EstimatedDelivery { get; private set; }

    public decimal Total { get; private set; }

    public string Currency { get; private set; } = "";

    public static Order Create(string id, OrderStatus status, DateOnly? shippedOn, DateOnly? estimatedDelivery, decimal total, string currency)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);

        return new Order(id, status, shippedOn, estimatedDelivery, total, currency);
    }
}
