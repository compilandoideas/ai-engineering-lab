using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Orders.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Orders.Domain.Customers;
using HitlSendReply.Modules.Orders.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Wolverine.EntityFrameworkCore;

namespace HitlSendReply.Modules.Orders.Infrastructure.Repositories;

/// <summary>
/// Customers in Postgres. Adding one opens a scope with its own context enrolled in Wolverine's
/// outbox, dispatches the customer's events in that scope and commits once: the customer and the
/// CustomerCreated integration event are stored together.
/// </summary>
internal sealed class CustomerRepository(IDbContextFactory<OrdersDbContext> contexts, IServiceScopeFactory scopes)
    : ICustomerRepository
{
    public async Task<Customer?> FindAsync(CustomerId customerId, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await db.Customers.AsNoTracking().SingleOrDefaultAsync(c => c.Id == customerId, cancellationToken);
    }

    public async Task<Customer?> FindByAddressAsync(string address, CancellationToken cancellationToken = default)
    {
        var normalized = address.Trim().ToLowerInvariant();
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await db.Customers.AsNoTracking().SingleOrDefaultAsync(c => c.Address == normalized, cancellationToken);
    }

    public async Task<IReadOnlyList<Customer>> ListAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await db.Customers.AsNoTracking().OrderBy(c => c.Name).ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        await using var scope = scopes.CreateAsyncScope();
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var outbox = scope.ServiceProvider.GetRequiredService<IDbContextOutbox>();
        outbox.Enroll(db);

        db.Customers.Add(customer);
        await scope.ServiceProvider.GetRequiredService<IDomainEventDispatcher>().DispatchAsync(customer, cancellationToken);
        await outbox.SaveChangesAndFlushMessagesAsync(cancellationToken);
    }
}
