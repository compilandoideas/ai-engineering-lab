using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Tickets;

/// <summary>
/// A support ticket as the system of record knows it, and the root its customer's orders are reached
/// through. Recipient and channel come from here, never from the model.
/// </summary>
public sealed class Ticket : AggregateRoot<string>
{
    // For EF Core: rebuilt from the database, without orders (see WithOrders).
    private Ticket()
    {
    }

    private Ticket(string id, string customerAddress, Channel channel, bool isClosed, IReadOnlyList<Order> orders, Language language)
        : base(id)
    {
        CustomerAddress = customerAddress;
        Channel = channel;
        IsClosed = isClosed;
        Orders = orders;
        Language = language;
    }

    public string CustomerAddress { get; private set; } = "";

    public Channel Channel { get; private set; }

    public bool IsClosed { get; private set; }

    /// <summary>
    /// Every order of the ticket's customer, most recent first. Not stored with the ticket: read from
    /// the system of record each time the ticket is loaded. A customer may have none yet.
    /// </summary>
    public IReadOnlyList<Order> Orders { get; private set; } = [];

    public Language Language { get; private set; }

    public static Ticket Create(
        string id,
        string customerAddress,
        Channel channel,
        bool isClosed,
        IEnumerable<Order> orders,
        Language language = Language.En)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(customerAddress);
        ArgumentNullException.ThrowIfNull(orders);

        return new Ticket(id, customerAddress, channel, isClosed, [.. orders], language);
    }

    /// <summary>The same ticket with the orders its customer has right now.</summary>
    public Ticket WithOrders(IEnumerable<Order> orders) => Create(Id, CustomerAddress, Channel, IsClosed, orders, Language);
}
