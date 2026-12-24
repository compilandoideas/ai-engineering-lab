namespace HitlSendReply.Customer.Mail;

/// <summary>
/// What a sample customer knows about their own order: the same facts support holds on the ticket
/// (seeded in the Replies module's InitialReplies migration). Support finds the ticket by the sender's
/// address and answers in the ticket's language, whatever the email says. Any other address can be
/// typed too: it has no ticket, so support cannot match it.
/// </summary>
public static class Customers
{
    public static readonly IReadOnlyList<CustomerProfile> Profiles =
    [
        new("li.wang@example.com", "en", "T-1002", false, "A-1077", "Delivered", new(2026, 11, 3), new(2026, 11, 7), 89.90m),
        new("ana.perez@example.com", "en", "T-1001", false, "A-1042", "Shipped", new(2026, 11, 12), new(2026, 11, 21), 129.90m),
        new("joao.silva@example.com", "en", "T-1003", false, "A-1103", "Processing", null, new(2026, 11, 28), 1500.00m),
        new("maria.gomez@example.com", "en", "T-1005", true, "A-0999", "Delivered", new(2026, 10, 2), new(2026, 10, 6), 60.00m),
        new("mateo.rojas@example.com", "es", "T-1002", false, "A-1077", "Delivered", new(2026, 11, 3), new(2026, 11, 7), 89.90m),
        new("lucia.fernandez@example.com", "es", "T-1001", false, "A-1042", "Shipped", new(2026, 11, 12), new(2026, 11, 21), 129.90m),
        new("valentina.soto@example.com", "es", "T-1003", false, "A-1103", "Processing", null, new(2026, 11, 28), 1500.00m),
        new("diego.munoz@example.com", "es", "T-1005", true, "A-0999", "Delivered", new(2026, 10, 2), new(2026, 10, 6), 60.00m),
    ];

    public static readonly IReadOnlyList<string> Samples = [.. Profiles.Select(p => p.Address)];

    public static CustomerProfile? Find(string address) =>
        Profiles.FirstOrDefault(p => string.Equals(p.Address, address.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>"ana.perez@example.com" is Ana Perez.</summary>
    public static string DisplayName(string address)
    {
        var at = address.IndexOf('@');
        var local = at > 0 ? address[..at] : address;
        var words = local.Split(['.', '_', '-'], StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', words.Select(w => char.ToUpperInvariant(w[0]) + w[1..]));
    }
}

/// <summary>One sample customer, their ticket and the order on it. Amounts are in USD.</summary>
public sealed record CustomerProfile(
    string Address,
    string Language,
    string TicketId,
    bool TicketClosed,
    string OrderId,
    string OrderStatus,
    DateOnly? ShippedOn,
    DateOnly Delivery,
    decimal Total);
