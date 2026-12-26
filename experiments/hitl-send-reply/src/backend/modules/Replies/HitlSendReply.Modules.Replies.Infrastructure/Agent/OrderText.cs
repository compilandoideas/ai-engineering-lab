using System.Globalization;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Infrastructure.Agent;

/// <summary>The order facts as text for a model: the agent's tools and the judges read the same words.</summary>
internal static class OrderText
{
    /// <summary>One order in a line, without its products.</summary>
    public static string Summary(Order order) => string.Create(CultureInfo.InvariantCulture,
        $"Order #{order.Id}. Status: {order.Status}. Shipped on: {order.ShippedOn?.ToString("yyyy-MM-dd") ?? "not shipped"}. " +
        $"Estimated delivery: {order.EstimatedDelivery?.ToString("yyyy-MM-dd") ?? "unknown"}. Total: {order.Total:0.00} {order.Currency}.");

    /// <summary>One order with its products: quantity, name, price each and what the line adds up to.</summary>
    public static string Detail(Order order) => order.Lines.Count == 0
        ? Summary(order)
        : $"{Summary(order)} Products: {string.Join("; ", order.Lines.Select(Line))}.";

    /// <summary>Every order of a ticket's customer, with products, one per line.</summary>
    public static string Facts(Ticket ticket) => ticket.Orders.Count == 0
        ? "The customer has no orders."
        : string.Join("\n", ticket.Orders.Select(Detail));

    private static string Line(OrderLine line) => string.Create(CultureInfo.InvariantCulture,
        $"{line.Quantity} x {line.Name} at {line.UnitPrice:0.00} each (subtotal {line.Subtotal:0.00})");
}
