using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Contracts.Orders;
using HitlSendReply.Modules.Orders.Domain.Customers;

namespace HitlSendReply.Modules.Orders.Application.Orders.CreateOrder;

/// <summary>
/// Creates an order for a customer, with its products. Without a number the order takes the next
/// free one of that customer.
/// </summary>
public sealed record CreateOrderCommand(
    CustomerId CustomerId,
    string? Number,
    string Status,
    DateOnly? ShippedOn,
    DateOnly? EstimatedDelivery,
    IReadOnlyList<CreateOrderLine> Lines)
    : ICommand<OrderDto>;

public sealed record CreateOrderLine(
    string Name,
    int Quantity,
    decimal UnitPrice);
