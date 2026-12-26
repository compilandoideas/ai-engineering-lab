using HitlSendReply.Common.Application.Orders;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Infrastructure.Repositories;

/// <summary>What the order catalog answers, as the orders a ticket carries.</summary>
internal static class CatalogOrders
{
    public static IReadOnlyList<Order> ToOrders(this IEnumerable<OrderFacts> facts) => [.. facts.Select(ToOrder)];

    /// <summary>The ticket with its customer's name and orders, taken from one read of several customers.</summary>
    public static Ticket WithCustomerFrom(
        this Ticket ticket,
        IReadOnlyDictionary<string, string> names,
        IReadOnlyDictionary<string, IReadOnlyList<OrderFacts>> orders) =>
        ticket.WithCustomer(
            names.GetValueOrDefault(ticket.CustomerAddress),
            orders.TryGetValue(ticket.CustomerAddress, out var facts) ? facts.ToOrders() : []);

    // A status this module does not know is a change in the catalog nobody told it about: fail loudly.
    private static Order ToOrder(OrderFacts facts) => Order.Create(
        facts.Number,
        Enum.Parse<OrderStatus>(facts.Status, ignoreCase: true),
        facts.ShippedOn,
        facts.EstimatedDelivery,
        facts.Total,
        facts.Currency,
        facts.Lines.Select(line => OrderLine.Create(line.Name, line.Quantity, line.UnitPrice)));
}
