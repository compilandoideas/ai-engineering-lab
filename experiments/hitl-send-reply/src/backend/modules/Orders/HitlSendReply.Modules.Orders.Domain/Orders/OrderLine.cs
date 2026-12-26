using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Orders.Domain.Orders;

/// <summary>One product of an order: what it is, how many and at what price each.</summary>
public sealed class OrderLine : Entity<Guid>
{
    // For EF Core: a line is created through Create and rebuilt from the database.
    private OrderLine()
    {
    }

    public string Name { get; private set; } = "";

    public int Quantity { get; private set; }

    public decimal UnitPrice { get; private set; }

    public decimal Subtotal => Quantity * UnitPrice;

    /// <summary>Where the line sits in its order, from 0: lines are read back in the order they were written.</summary>
    public int Position { get; private set; }

    internal void PlaceAt(int position) => Position = position;

    public static Result<OrderLine> Create(string name, int quantity, decimal unitPrice, Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<OrderLine>(OrderErrors.LineWithoutName);
        }

        if (quantity < 1)
        {
            return Result.Failure<OrderLine>(OrderErrors.LineQuantity(name.Trim(), quantity));
        }

        if (unitPrice < 0)
        {
            return Result.Failure<OrderLine>(OrderErrors.LinePrice(name.Trim(), unitPrice));
        }

        return new OrderLine { Id = id ?? Guid.CreateVersion7(), Name = name.Trim(), Quantity = quantity, UnitPrice = unitPrice };
    }
}
