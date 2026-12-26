using HitlSendReply.Contracts.Orders;

namespace HitlSendReply.Web.Client.Orders;

/// <summary>
/// The order being written in the dialog, before it is sent: its products, what they add up to and
/// what is still missing. The API checks the same rules again; this only spares a round trip.
/// </summary>
public sealed class OrderDraft
{
    public static readonly IReadOnlyList<string> Statuses = ["Processing", "Shipped", "Delivered", "Cancelled"];

    public Guid? CustomerId { get; set; }

    public string Number { get; set; } = "";

    public string Status { get; set; } = Statuses[0];

    public DateOnly? ShippedOn { get; set; }

    public DateOnly? EstimatedDelivery { get; set; }

    public List<OrderDraftLine> Lines { get; } = [new()];

    /// <summary>Lines with a name: an empty row left at the end is not a product.</summary>
    public IReadOnlyList<OrderDraftLine> Products => [.. Lines.Where(l => !string.IsNullOrWhiteSpace(l.Name))];

    public decimal Total => Products.Sum(l => l.Subtotal);

    /// <summary>An order still being prepared has not shipped: its date is not asked for and not sent.</summary>
    public bool AsksShipDate => Status != "Processing";

    public bool NeedsShipDate => Status is "Shipped" or "Delivered";

    public void AddLine() => Lines.Add(new OrderDraftLine());

    public void RemoveLine(OrderDraftLine line)
    {
        Lines.Remove(line);
        if (Lines.Count == 0)
        {
            Lines.Add(new OrderDraftLine());
        }
    }

    /// <summary>What stops the order from being sent, or null when it can be.</summary>
    public OrderDraftProblem? Problem =>
        CustomerId is null ? OrderDraftProblem.NoCustomer
        : Products.Count == 0 ? OrderDraftProblem.NoProducts
        : NeedsShipDate && ShippedOn is null ? OrderDraftProblem.NoShipDate
        : null;

    public CreateOrderRequest ToRequest() => new(
        CustomerId ?? throw new InvalidOperationException("The draft has no customer."),
        string.IsNullOrWhiteSpace(Number) ? null : Number.Trim(),
        Status,
        AsksShipDate ? ShippedOn : null,
        EstimatedDelivery,
        [.. Products.Select(l => new CreateOrderLineRequest(l.Name.Trim(), l.Quantity, l.UnitPrice))]);
}

public sealed class OrderDraftLine
{
    public string Name { get; set; } = "";

    public int Quantity { get; set; } = 1;

    public decimal UnitPrice { get; set; }

    public decimal Subtotal => Quantity * UnitPrice;
}

public enum OrderDraftProblem
{
    NoCustomer,
    NoProducts,
    NoShipDate,
}
