using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Contracts.Orders;
using HitlSendReply.Modules.Orders.Domain.Orders;

namespace HitlSendReply.Modules.Orders.Application.Orders.GetOrder;

/// <summary>One order with its products.</summary>
public sealed record GetOrderQuery(OrderId OrderId) : IQuery<OrderDto>;
