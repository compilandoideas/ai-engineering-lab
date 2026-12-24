using System.Collections.Concurrent;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Orders.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Orders.Domain.Customers;
using HitlSendReply.Modules.Orders.Infrastructure.Seeding;
using Microsoft.Extensions.DependencyInjection;

namespace HitlSendReply.Modules.Orders.Infrastructure.Repositories;

/// <summary>
/// Customers for as long as the process lives (no database: tests, a run without Aspire), starting
/// with the samples. Adding one dispatches the events it raised, in a scope of their own; built
/// without a container (unit tests), the events stay on the customer.
/// </summary>
public sealed class InMemoryCustomerRepository(IServiceScopeFactory? scopes = null) : ICustomerRepository
{
    private readonly ConcurrentDictionary<Guid, Customer> _customers = new(SampleOrders.BuildCustomers().ToDictionary(c => c.Id));

    public Task<Customer?> FindAsync(Guid customerId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_customers.GetValueOrDefault(customerId));

    public Task<Customer?> FindByAddressAsync(string address, CancellationToken cancellationToken = default)
    {
        var normalized = address.Trim().ToLowerInvariant();
        return Task.FromResult(_customers.Values.FirstOrDefault(c => c.Address == normalized));
    }

    public Task<IReadOnlyList<Customer>> ListAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Customer>>([.. _customers.Values.OrderBy(c => c.Name, StringComparer.Ordinal)]);

    public async Task AddAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        _customers[customer.Id] = customer;
        if (scopes is null)
        {
            return;
        }

        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IDomainEventDispatcher>().DispatchAsync(customer, cancellationToken);
    }
}
