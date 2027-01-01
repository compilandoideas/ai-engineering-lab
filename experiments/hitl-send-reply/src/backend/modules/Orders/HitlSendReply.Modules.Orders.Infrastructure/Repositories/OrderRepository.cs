using HitlSendReply.Common.Application.Exceptions;
using HitlSendReply.Modules.Orders.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Orders.Domain.Customers;
using HitlSendReply.Modules.Orders.Domain.Orders;
using HitlSendReply.Modules.Orders.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace HitlSendReply.Modules.Orders.Infrastructure.Repositories;

/// <summary>Orders in Postgres, each read with its lines. One short context per operation.</summary>
internal sealed class OrderRepository(IDbContextFactory<OrdersDbContext> contexts) : IOrderRepository
{
    public async Task<Order?> FindAsync(OrderId orderId, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await db.Orders.AsNoTracking().SingleOrDefaultAsync(o => o.Id == orderId, cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> ListAsync(CustomerId? customerId = null, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var found = db.Orders.AsNoTracking();

        if (customerId is { } owner)
            found = found.Where(o => o.CustomerId == owner);

        return await found
            .OrderByDescending(o => o.CreatedAt)
            .ThenBy(o => o.Number)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> NumbersOfAsync(CustomerId customerId, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await db.Orders.AsNoTracking().Where(o => o.CustomerId == customerId).Select(o => o.Number).ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveStatusAsync(Order order, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);

        // Only the row this order was read from: one saved by someone else in between has another version.
        var saved = await db.Orders
            .Where(o => o.Id == order.Id && o.Version == order.Version)
            .ExecuteUpdateAsync(
                update => update
                    .SetProperty(o => o.Status, order.Status)
                    .SetProperty(o => o.ShippedOn, order.ShippedOn)
                    .SetProperty(o => o.EstimatedDelivery, order.EstimatedDelivery),
                cancellationToken);

        if (saved == 0)
            throw new ConcurrencyConflictException($"Order {order.Number}");
    }
}
