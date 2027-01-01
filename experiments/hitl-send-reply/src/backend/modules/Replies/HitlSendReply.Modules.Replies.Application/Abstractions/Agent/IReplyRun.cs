using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Application.Abstractions.Agent;

/// <summary>One agent run on one ticket. It can stop while a person decides and continue in another request.</summary>
public interface IReplyRun
{
    TicketId TicketId { get; }

    ReplyRunStatus Status { get; }

    /// <summary>What a person must decide before the run can continue.</summary>
    IReadOnlyList<ApprovalPrompt> PendingReviews { get; }

    /// <summary>The agent's last message to the operator (not the reply to the customer).</summary>
    string FinalText { get; }

    int ApprovalRounds { get; }
}
