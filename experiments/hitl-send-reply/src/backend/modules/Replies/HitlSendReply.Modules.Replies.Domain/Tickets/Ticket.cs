using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Tickets;

/// <summary>
/// A support ticket as the system of record knows it, and the root its order is reached through.
/// Recipient and channel come from here, never from the model.
/// </summary>
public sealed class Ticket : AggregateRoot<string>
{
    // For EF Core: rebuilt from the database.
    private Ticket()
    {
    }

    private Ticket(string id, string customerAddress, Channel channel, bool isClosed, Order order, Language language)
        : base(id)
    {
        CustomerAddress = customerAddress;
        Channel = channel;
        IsClosed = isClosed;
        Order = order;
        Language = language;
    }

    public string CustomerAddress { get; private set; } = "";

    public Channel Channel { get; private set; }

    public bool IsClosed { get; private set; }

    public Order Order { get; private set; } = null!;

    public Language Language { get; private set; }

    public static Ticket Create(string id, string customerAddress, Channel channel, bool isClosed, Order order, Language language = Language.En)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(customerAddress);
        ArgumentNullException.ThrowIfNull(order);

        return new Ticket(id, customerAddress, channel, isClosed, order, language);
    }
}
