namespace HitlSendReply.Common.Application.Orders;

/// <summary>
/// What a customer bought, as the system of record knows it. The Orders module implements it; any
/// other module reads orders through here and never touches the Orders tables or types.
/// </summary>
public interface IOrderCatalog
{
    /// <summary>The orders of the customer with that address, most recent first. Empty when there is no such customer.</summary>
    Task<IReadOnlyList<OrderFacts>> ForCustomerAsync(string address, CancellationToken cancellationToken = default);

    /// <summary>
    /// The orders of several customers in one read, by address (case does not matter). An address
    /// with no customer or no orders is simply absent.
    /// </summary>
    Task<IReadOnlyDictionary<string, IReadOnlyList<OrderFacts>>> ForCustomersAsync(
        IReadOnlyCollection<string> addresses, CancellationToken cancellationToken = default);

    /// <summary>
    /// The names of the customers with those addresses, by address (case does not matter). An
    /// address with no customer is simply absent.
    /// </summary>
    Task<IReadOnlyDictionary<string, string>> NamesAsync(
        IReadOnlyCollection<string> addresses, CancellationToken cancellationToken = default);
}
