using HitlSendReply.Modules.Orders.Domain.Customers;

namespace HitlSendReply.Modules.Orders.Domain.Abstractions.Repositories;

/// <summary>The customers. Adding one also dispatches its domain events, in the same transaction.</summary>
public interface ICustomerRepository
{
    Task<Customer?> FindAsync(CustomerId customerId, CancellationToken cancellationToken = default);

    Task<Customer?> FindByAddressAsync(string address, CancellationToken cancellationToken = default);

    /// <summary>Every customer, by name.</summary>
    Task<IReadOnlyList<Customer>> ListAsync(CancellationToken cancellationToken = default);

    Task AddAsync(Customer customer, CancellationToken cancellationToken = default);
}
