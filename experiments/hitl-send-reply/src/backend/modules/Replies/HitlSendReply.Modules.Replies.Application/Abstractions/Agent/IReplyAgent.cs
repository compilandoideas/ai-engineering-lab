using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Application.Abstractions.Agent;

/// <summary>
/// The agent that drafts replies and proposes send_reply. The application never sees how it is
/// built (Microsoft Agent Framework today): it starts a run, and resumes it with a person's verdict.
/// </summary>
public interface IReplyAgent
{
    Task<IReplyRun> StartAsync(TicketId ticketId, string customerMessage, CancellationToken cancellationToken = default);

    /// <summary>
    /// Records the verdict on one pending review and continues when nothing else is pending.
    /// Throws <see cref="EditRefusedException"/> when an edited text breaks a deterministic rule.
    /// </summary>
    Task<IReplyRun> ResumeAsync(IReplyRun run, string callId, HumanVerdict verdict, CancellationToken cancellationToken = default);
}
