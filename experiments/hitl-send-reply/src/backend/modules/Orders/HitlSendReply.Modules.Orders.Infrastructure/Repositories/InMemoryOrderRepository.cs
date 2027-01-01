using System.Collections.Concurrent;
using HitlSendReply.Modules.Orders.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Orders.Domain.Customers;
using HitlSendReply.Modules.Orders.Domain.Orders;
using HitlSendReply.Modules.Orders.Infrastructure.Seeding;

namespace HitlSendReply.Modules.Orders.Infrastructure.Repositories;

/// <summary>Orders for as long as the process lives (no database), starting with the samples.</summary>
public sealed class InMemoryOrderRepository : IOrderRepository
{
    private readonly ConcurrentDictionary<OrderId, Order> _orders = new(SampleOrders.BuildOrders().ToDictionary(o => o.Id));

    public Task<Order?> FindAsync(OrderId orderId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_orders.GetValueOrDefault(orderId));

    public Task<IReadOnlyList<Order>> ListAsync(CustomerId? customerId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Order>>(
        [
            .. _orders.Values
                .Where(o => customerId is null || o.CustomerId == customerId)
                .OrderByDescending(o => o.CreatedAt)
                .ThenBy(o => o.Number, StringComparer.Ordinal),
        ]);

    public Task<IReadOnlyList<string>> NumbersOfAsync(CustomerId customerId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<string>>([.. _orders.Values.Where(o => o.CustomerId == customerId).Select(o => o.Number)]);

    public Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        _orders[order.Id] = order;
        return Task.CompletedTask;
    }

    public Task SaveStatusAsync(Order order, CancellationToken cancellationToken = default)
    {
        _orders[order.Id] = order;
        return Task.CompletedTask;
    }
}
