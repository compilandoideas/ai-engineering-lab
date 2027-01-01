using HitlSendReply.Modules.Orders.Domain.Customers;
using HitlSendReply.Modules.Orders.Domain.Orders;

namespace HitlSendReply.Modules.Orders.Domain.Abstractions.Repositories;

/// <summary>The orders, each with its lines.</summary>
public interface IOrderRepository
{
    Task<Order?> FindAsync(OrderId orderId, CancellationToken cancellationToken = default);

    /// <summary>The orders of one customer, or of all when no customer is given; newest first.</summary>
    Task<IReadOnlyList<Order>> ListAsync(CustomerId? customerId = null, CancellationToken cancellationToken = default);

    /// <summary>The numbers one customer's orders already use.</summary>
    Task<IReadOnlyList<string>> NumbersOfAsync(CustomerId customerId, CancellationToken cancellationToken = default);

    Task AddAsync(Order order, CancellationToken cancellationToken = default);

    /// <summary>Saves the status and dates of an order that already exists.</summary>
    Task SaveStatusAsync(Order order, CancellationToken cancellationToken = default);
}
