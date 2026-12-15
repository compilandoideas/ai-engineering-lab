using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Domain.Runs;

/// <summary>
/// A reply that left for the customer: the exact text, where it went and when, and whether its channel
/// has delivered it yet.
/// </summary>
public sealed class SentReply : ValueObject
{
    private SentReply(
        ReplyKey key,
        string recipient,
        Channel channel,
        string text,
        DateTimeOffset sentAt,
        DeliveryStatus delivery,
        string? deliveryError)
    {
        Key = key;
        Recipient = recipient;
        Channel = channel;
        Text = text;
        SentAt = sentAt;
        Delivery = delivery;
        DeliveryError = deliveryError;
    }

    public ReplyKey Key { get; }

    public string Recipient { get; }

    public Channel Channel { get; }

    public string Text { get; }

    public DateTimeOffset SentAt { get; }

    public DeliveryStatus Delivery { get; }

    /// <summary>Why the channel could not deliver it, when Delivery is Failed.</summary>
    public string? DeliveryError { get; }

    /// <summary>A reply just sent: Queued until its channel reports.</summary>
    public static SentReply Create(ReplyKey key, string recipient, Channel channel, string text, DateTimeOffset sentAt) =>
        new(key, recipient, channel, text, sentAt, DeliveryStatus.Queued, null);

    /// <summary>A reply as it was stored, with the delivery status it had reached.</summary>
    public static SentReply Restore(
        ReplyKey key,
        string recipient,
        Channel channel,
        string text,
        DateTimeOffset sentAt,
        DeliveryStatus delivery,
        string? deliveryError) =>
        new(key, recipient, channel, text, sentAt, delivery, deliveryError);

    /// <summary>The same reply, delivered.</summary>
    public SentReply Delivered() => new(Key, Recipient, Channel, Text, SentAt, DeliveryStatus.Delivered, null);

    /// <summary>The same reply, given up on by its channel.</summary>
    public SentReply Failed(string error) => new(Key, Recipient, Channel, Text, SentAt, DeliveryStatus.Failed, error);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Key;
        yield return Recipient;
        yield return Channel;
        yield return Text;
        yield return SentAt;
        yield return Delivery;
        yield return DeliveryError;
    }
}
