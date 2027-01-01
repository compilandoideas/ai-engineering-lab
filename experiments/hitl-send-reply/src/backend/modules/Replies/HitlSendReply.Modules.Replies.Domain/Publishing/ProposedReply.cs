using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Domain.Publishing;

/// <summary>What the agent asked to send: ticket id and text. Nothing else is trusted from the model.</summary>
public sealed class ProposedReply : ValueObject
{
    private ProposedReply(TicketId ticketId, string text)
    {
        TicketId = ticketId;
        Text = text;
    }

    public TicketId TicketId { get; }

    public string Text { get; }

    public ReplyKey Key => ReplyKey.For(TicketId, Text);

    public static ProposedReply Create(TicketId ticketId, string text) => new(ticketId, text);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return TicketId;
        yield return Text;
    }
}
