using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Tickets;

/// <summary>One product of an order, as a reply may state it: what it is, how many and at what price each.</summary>
public sealed class OrderLine : ValueObject
{
    private OrderLine(string name, int quantity, decimal unitPrice)
    {
        Name = name;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }

    public string Name { get; }

    public int Quantity { get; }

    public decimal UnitPrice { get; }

    public decimal Subtotal => Quantity * UnitPrice;

    public static OrderLine Create(string name, int quantity, decimal unitPrice)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfLessThan(quantity, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(unitPrice);

        return new OrderLine(name.Trim(), quantity, unitPrice);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Name;
        yield return Quantity;
        yield return UnitPrice;
    }
}
