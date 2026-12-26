using HitlSendReply.Contracts.Orders;

namespace HitlSendReply.Web.Client.Orders;

/// <summary>
/// The status being picked for an order that exists, with its dates. An order still being prepared
/// has not shipped: its shipping date is not asked for and not sent.
/// </summary>
public sealed class OrderStatusChange
{
    public string Status { get; set; } = OrderDraft.Statuses[0];

    public DateOnly? ShippedOn { get; set; }

    public DateOnly? EstimatedDelivery { get; set; }

    public bool AsksShipDate => Status != "Processing";

    public static OrderStatusChange From(OrderDto order) => new()
    {
        Status = order.Status,
        ShippedOn = order.ShippedOn,
        EstimatedDelivery = order.EstimatedDelivery,
    };

    /// <summary>Nothing to save while the order already has this status and these dates.</summary>
    public bool DiffersFrom(OrderDto order) =>
        Status != order.Status || SentShippedOn != order.ShippedOn || EstimatedDelivery != order.EstimatedDelivery;

    public ChangeOrderStatusRequest ToRequest() => new(Status, SentShippedOn, EstimatedDelivery);

    private DateOnly? SentShippedOn => AsksShipDate ? ShippedOn : null;
}
