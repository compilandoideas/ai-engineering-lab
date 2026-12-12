namespace HitlSendReply.Modules.Replies.Domain.Publishing;

/// <summary>What the agent asked to send: ticket id and text. Nothing else is trusted from the model.</summary>
public sealed record ProposedReply(string TicketId, string Text)
{
    public ReplyKey Key => ReplyKey.For(TicketId, Text);
}
