namespace HitlSendReply.Customer.Mail;

/// <summary>
/// The addresses offered to write from: the sample customers support starts with. Any other address
/// can be typed too. What support holds for an address (ticket and orders) is not kept here: it is
/// asked for, one address at a time (see <see cref="TicketClient"/>).
/// </summary>
public static class Customers
{
    public static readonly IReadOnlyList<string> Samples =
    [
        "li.wang@example.com",
        "ana.perez@example.com",
        "joao.silva@example.com",
        "maria.gomez@example.com",
        "mateo.rojas@example.com",
        "lucia.fernandez@example.com",
        "valentina.soto@example.com",
        "diego.munoz@example.com",
    ];

    /// <summary>"ana.perez@example.com" is Ana Perez.</summary>
    public static string DisplayName(string address)
    {
        var at = address.IndexOf('@');
        var local = at > 0 ? address[..at] : address;
        var words = local.Split(['.', '_', '-'], StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', words.Select(w => char.ToUpperInvariant(w[0]) + w[1..]));
    }
}
