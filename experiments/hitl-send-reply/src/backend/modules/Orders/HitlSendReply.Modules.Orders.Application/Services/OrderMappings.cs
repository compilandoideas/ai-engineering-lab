using HitlSendReply.Contracts.Orders;
using HitlSendReply.Modules.Orders.Domain.Customers;
using HitlSendReply.Modules.Orders.Domain.Orders;

namespace HitlSendReply.Modules.Orders.Application.Services;

/// <summary>From the aggregates to the HTTP contract.</summary>
internal static class OrderMappings
{
    public static CustomerDto ToDto(this Customer customer) =>
        new(customer.Id.Value, customer.Name, customer.Address, customer.Language);

    public static OrderDto ToDto(this Order order, Customer customer) =>
        new(
            order.Id.Value,
            customer.Id.Value,
            customer.Name,
            customer.Address,
            order.Number,
            order.Status.ToString(),
            order.ShippedOn,
            order.EstimatedDelivery,
            order.Total,
            order.Currency,
            [.. order.Lines.Select(line => new OrderLineDto(line.Name, line.Quantity, line.UnitPrice, line.Subtotal))]);
}
