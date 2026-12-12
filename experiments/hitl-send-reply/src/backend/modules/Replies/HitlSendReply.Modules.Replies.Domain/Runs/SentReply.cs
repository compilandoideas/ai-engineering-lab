using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Domain.Runs;

/// <summary>A reply that was delivered: the exact text, where it went and when.</summary>
public sealed class SentReply : ValueObject
{
    private SentReply(ReplyKey key, string recipient, Channel channel, string text, DateTimeOffset sentAt)
    {
        Key = key;
        Recipient = recipient;
        Channel = channel;
        Text = text;
        SentAt = sentAt;
    }

    public ReplyKey Key { get; }

    public string Recipient { get; }

    public Channel Channel { get; }

    public string Text { get; }

    public DateTimeOffset SentAt { get; }

    public static SentReply Create(ReplyKey key, string recipient, Channel channel, string text, DateTimeOffset sentAt) =>
        new(key, recipient, channel, text, sentAt);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Key;
        yield return Recipient;
        yield return Channel;
        yield return Text;
        yield return SentAt;
    }
}
