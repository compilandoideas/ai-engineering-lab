using HitlSendReply.Common.Application.Orders;
using HitlSendReply.Modules.Orders.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Orders.Domain.Orders;

namespace HitlSendReply.Modules.Orders.Infrastructure.Catalog;

/// <summary>
/// The door other modules read orders through. It sits on the repositories, so it answers the same
/// from Postgres and from memory.
/// </summary>
internal sealed class OrderCatalog(ICustomerRepository customers, IOrderRepository orders) : IOrderCatalog
{
    public async Task<IReadOnlyList<OrderFacts>> ForCustomerAsync(string address, CancellationToken cancellationToken = default)
    {
        if (await customers.FindByAddressAsync(address, cancellationToken) is not { } customer)
            return [];

        return [.. (await orders.ListAsync(customer.Id, cancellationToken)).Select(ToFacts)];
    }

    public async Task<IReadOnlyDictionary<string, IReadOnlyList<OrderFacts>>> ForCustomersAsync(
        IReadOnlyCollection<string> addresses, CancellationToken cancellationToken = default)
    {
        var wanted = addresses.Select(a => a.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var owners = (await customers.ListAsync(cancellationToken))
            .Where(c => wanted.Contains(c.Address))
            .ToDictionary(c => c.Id, c => c.Address);
        var result = new Dictionary<string, IReadOnlyList<OrderFacts>>(StringComparer.OrdinalIgnoreCase);

        if (owners.Count == 0)
            return result;

        // The repository already returns them most recent first; grouping keeps that order.
        foreach (var group in (await orders.ListAsync(cancellationToken: cancellationToken))
            .Where(o => owners.ContainsKey(o.CustomerId))
            .GroupBy(o => o.CustomerId))
        {
            result[owners[group.Key]] = [.. group.Select(ToFacts)];
        }

        return result;
    }

    public async Task<IReadOnlyDictionary<string, string>> NamesAsync(
        IReadOnlyCollection<string> addresses, CancellationToken cancellationToken = default)
    {
        var wanted = addresses.Select(a => a.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var customer in (await customers.ListAsync(cancellationToken)).Where(c => wanted.Contains(c.Address)))
        {
            result[customer.Address] = customer.Name;
        }

        return result;
    }

    private static OrderFacts ToFacts(Order order) => new(
        order.Number,
        order.Status.ToString(),
        order.ShippedOn,
        order.EstimatedDelivery,
        order.Total,
        order.Currency,
        order.CreatedAt,
        [.. order.Lines.Select(line => new OrderLineFacts(line.Name, line.Quantity, line.UnitPrice))]);
}
