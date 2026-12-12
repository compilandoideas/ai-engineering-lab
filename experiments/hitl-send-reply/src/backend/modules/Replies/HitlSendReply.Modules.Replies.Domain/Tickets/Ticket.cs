using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Tickets;

/// <summary>
/// A support ticket as the system of record knows it, and the root its order is reached through.
/// Recipient and channel come from here, never from the model.
/// </summary>
public sealed class Ticket : AggregateRoot<string>
{
    private Ticket(string id, string customerAddress, Channel channel, bool isClosed, Order order, Language language)
        : base(id)
    {
        CustomerAddress = customerAddress;
        Channel = channel;
        IsClosed = isClosed;
        Order = order;
        Language = language;
    }

    public string CustomerAddress { get; }

    public Channel Channel { get; }

    public bool IsClosed { get; }

    public Order Order { get; }

    public Language Language { get; }

    public static Ticket Create(string id, string customerAddress, Channel channel, bool isClosed, Order order, Language language = Language.En)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(customerAddress);
        ArgumentNullException.ThrowIfNull(order);

        return new Ticket(id, customerAddress, channel, isClosed, order, language);
    }
}
