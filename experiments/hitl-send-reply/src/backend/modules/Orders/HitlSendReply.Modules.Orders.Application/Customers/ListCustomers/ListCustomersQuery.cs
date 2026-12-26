using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Contracts.Orders;

namespace HitlSendReply.Modules.Orders.Application.Customers.ListCustomers;

/// <summary>Every customer, by name.</summary>
public sealed record ListCustomersQuery : IQuery<IReadOnlyList<CustomerDto>>;
