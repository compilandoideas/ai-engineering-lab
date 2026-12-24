using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Contracts.Orders;

namespace HitlSendReply.Modules.Orders.Application.Orders.GetOrder;

/// <summary>One order with its products.</summary>
public sealed record GetOrderQuery(Guid OrderId) : IQuery<OrderDto>;
