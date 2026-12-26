using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Contracts.Orders;

namespace HitlSendReply.Modules.Orders.Application.Orders.ListOrders;

/// <summary>The orders of one customer, or every order when no customer is given; newest first.</summary>
public sealed record ListOrdersQuery(Guid? CustomerId = null) : IQuery<IReadOnlyList<OrderDto>>;
