using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Runs;

/// <summary>A person rejected a pending reply; the agent is told why and may draft again.</summary>
public sealed class ReplyRejectedDomainEvent(string runId, string callId, string ticketId, string reviewer, string reason) : DomainEvent
{
    public string RunId { get; } = runId;

    public string CallId { get; } = callId;

    public string TicketId { get; } = ticketId;

    public string Reviewer { get; } = reviewer;

    public string Reason { get; } = reason;
}
