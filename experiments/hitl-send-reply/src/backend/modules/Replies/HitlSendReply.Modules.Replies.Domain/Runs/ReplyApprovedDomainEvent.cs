using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Runs;

/// <summary>A person approved a pending reply. Edited: they approved their own version instead.</summary>
public sealed class ReplyApprovedDomainEvent(string runId, string callId, string ticketId, string reviewer, bool edited) : DomainEvent
{
    public string RunId { get; } = runId;

    public string CallId { get; } = callId;

    public string TicketId { get; } = ticketId;

    public string Reviewer { get; } = reviewer;

    public bool Edited { get; } = edited;
}
