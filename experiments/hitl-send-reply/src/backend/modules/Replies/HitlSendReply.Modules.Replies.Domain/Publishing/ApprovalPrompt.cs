using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Domain.Publishing;

/// <summary>What the reviewer sees: the exact text, where it goes, and why it was escalated.</summary>
public sealed class ApprovalPrompt : ValueObject
{
    private ApprovalPrompt(string callId, TicketId ticketId, string recipient, Channel channel, string text, PolicyDecision decision)
    {
        CallId = callId;
        TicketId = ticketId;
        Recipient = recipient;
        Channel = channel;
        Text = text;
        Decision = decision;
    }

    public string CallId { get; }

    public TicketId TicketId { get; }

    public string Recipient { get; }

    public Channel Channel { get; }

    public string Text { get; }

    public PolicyDecision Decision { get; }

    public static ApprovalPrompt Create(string callId, TicketId ticketId, string recipient, Channel channel, string text, PolicyDecision decision) =>
        new(callId, ticketId, recipient, channel, text, decision);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return CallId;
        yield return TicketId;
        yield return Recipient;
        yield return Channel;
        yield return Text;
        yield return Decision;
    }
}
