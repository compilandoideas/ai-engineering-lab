using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Orders.Domain.Customers;

namespace HitlSendReply.Modules.Orders.Domain.Orders;

/// <summary>
/// What a customer bought: its products, where it is on its way and what it cost. The number is the
/// one the customer knows ("A-1042"), unique among that customer's orders. The total is the sum of
/// its lines, never typed.
/// </summary>
public sealed class Order : AggregateRoot<OrderId>
{
    public const string DefaultCurrency = "USD";

    private readonly List<OrderLine> _lines = [];

    // For EF Core: an order is created through Create and rebuilt from the database.
    private Order()
    {
    }

    public CustomerId CustomerId { get; private set; }

    public string Number { get; private set; } = "";

    public OrderStatus Status { get; private set; }

    public DateOnly? ShippedOn { get; private set; }

    public DateOnly? EstimatedDelivery { get; private set; }

    public string Currency { get; private set; } = DefaultCurrency;

    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyList<OrderLine> Lines => [.. _lines.OrderBy(line => line.Position)];

    public decimal Total => _lines.Sum(line => line.Subtotal);

    public static Result<Order> Create(
        OrderId id,
        CustomerId customerId,
        string number,
        OrderStatus status,
        DateOnly? shippedOn,
        DateOnly? estimatedDelivery,
        IReadOnlyCollection<OrderLine> lines,
        DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(number))
            return Result.Failure<Order>(OrderErrors.NumberRequired);

        if (lines.Count == 0)
            return Result.Failure<Order>(OrderErrors.NoLines);

        if (CheckDates(status, shippedOn, estimatedDelivery) is { } problem)
            return Result.Failure<Order>(problem);

        var order = new Order
        {
            Id = id,
            CustomerId = customerId,
            Number = number.Trim().ToUpperInvariant(),
            Status = status,
            ShippedOn = shippedOn,
            EstimatedDelivery = estimatedDelivery,
            CreatedAt = createdAt,
        };

        foreach (var (line, position) in lines.Select((line, position) => (line, position)))
        {
            line.PlaceAt(position);
            order._lines.Add(line);
        }

        return order;
    }

    /// <summary>
    /// Moves the order to another status with its dates, under the same rules as a new order. The
    /// products and the number never change.
    /// </summary>
    public Result ChangeStatus(OrderStatus status, DateOnly? shippedOn, DateOnly? estimatedDelivery)
    {
        if (CheckDates(status, shippedOn, estimatedDelivery) is { } problem)
            return Result.Failure(problem);

        Status = status;
        ShippedOn = shippedOn;
        EstimatedDelivery = estimatedDelivery;

        return Result.Success();
    }

    // An order on its way, or arrived, left on a known day; one still being prepared did not leave.
    private static Error? CheckDates(OrderStatus status, DateOnly? shippedOn, DateOnly? estimatedDelivery)
    {
        if (status is OrderStatus.Shipped or OrderStatus.Delivered && shippedOn is null)
            return OrderErrors.ShippedWithoutDate(status);

        if (status is OrderStatus.Processing && shippedOn is not null)
            return OrderErrors.ProcessingWithShipDate;

        if (shippedOn is { } shipped && estimatedDelivery is { } delivery && delivery < shipped)
            return OrderErrors.DeliveryBeforeShipping;

        return null;
    }
}
