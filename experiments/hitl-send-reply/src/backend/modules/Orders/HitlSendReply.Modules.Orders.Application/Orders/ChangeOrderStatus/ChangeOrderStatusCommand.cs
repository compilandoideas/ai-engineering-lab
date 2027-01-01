using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Contracts.Orders;
using HitlSendReply.Modules.Orders.Domain.Orders;

namespace HitlSendReply.Modules.Orders.Application.Orders.ChangeOrderStatus;

/// <summary>Moves an order to another status, with the dates that status needs.</summary>
public sealed record ChangeOrderStatusCommand(
    OrderId OrderId,
    string Status,
    DateOnly? ShippedOn,
    DateOnly? EstimatedDelivery)
    : ICommand<OrderDto>;
