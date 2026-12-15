using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Publishing;

/// <summary>What the agent asked to send: ticket id and text. Nothing else is trusted from the model.</summary>
public sealed class ProposedReply : ValueObject
{
    private ProposedReply(string ticketId, string text)
    {
        TicketId = ticketId;
        Text = text;
    }

    public string TicketId { get; }

    public string Text { get; }

    public ReplyKey Key => ReplyKey.For(TicketId, Text);

    public static ProposedReply Create(string ticketId, string text) => new(ticketId, text);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return TicketId;
        yield return Text;
    }
}
