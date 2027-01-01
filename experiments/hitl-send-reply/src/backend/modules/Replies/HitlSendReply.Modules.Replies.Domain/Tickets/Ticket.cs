using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Tickets;

/// <summary>
/// A support ticket as the system of record knows it, and the root its customer's orders are reached
/// through. Recipient and channel come from here, never from the model.
/// </summary>
public sealed class Ticket : AggregateRoot<TicketId>
{
    // For EF Core: rebuilt from the database, without orders (see WithOrders).
    private Ticket()
    {
    }

    private Ticket(
        TicketId id,
        string customerAddress,
        Channel channel,
        bool isClosed,
        IReadOnlyList<Order> orders,
        Language language,
        string customerName)
        : base(id)
    {
        CustomerAddress = customerAddress;
        CustomerName = customerName;
        Channel = channel;
        IsClosed = isClosed;
        Orders = orders;
        Language = language;
    }

    public string CustomerAddress { get; private set; } = "";

    /// <summary>
    /// The customer's name as the system of record has it, or empty when it has no such customer.
    /// Not stored with the ticket: read with the orders each time the ticket is loaded.
    /// </summary>
    public string CustomerName { get; private set; } = "";

    public Channel Channel { get; private set; }

    public bool IsClosed { get; private set; }

    /// <summary>
    /// Every order of the ticket's customer, most recent first. Not stored with the ticket: read from
    /// the system of record each time the ticket is loaded. A customer may have none yet.
    /// </summary>
    public IReadOnlyList<Order> Orders { get; private set; } = [];

    public Language Language { get; private set; }

    public static Ticket Create(
        TicketId id,
        string customerAddress,
        Channel channel,
        bool isClosed,
        IEnumerable<Order> orders,
        Language language = Language.En,
        string customerName = "")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id.Value);
        ArgumentException.ThrowIfNullOrWhiteSpace(customerAddress);
        ArgumentNullException.ThrowIfNull(orders);

        return new Ticket(id, customerAddress, channel, isClosed, [.. orders], language, customerName?.Trim() ?? "");
    }

    /// <summary>The same ticket with the name and the orders its customer has right now.</summary>
    public Ticket WithCustomer(string? name, IEnumerable<Order> orders) =>
        Create(Id, CustomerAddress, Channel, IsClosed, orders, Language, name ?? CustomerName);
}
