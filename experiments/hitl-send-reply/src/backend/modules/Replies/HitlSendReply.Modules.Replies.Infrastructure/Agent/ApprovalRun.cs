using HitlSendReply.Modules.Replies.Application.Abstractions.Agent;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace HitlSendReply.Modules.Replies.Infrastructure.Agent;

/// <summary>
/// One Microsoft Agent Framework run on one ticket that can stop while a person decides and continue
/// later, in another request. It keeps the framework session and the answers already given in the current round.
/// Not thread-safe: the caller serializes access to a run.
/// </summary>
public sealed class ApprovalRun : IReplyRun
{
    private readonly Dictionary<string, (ToolApprovalRequestContent Request, ApprovalPrompt Prompt)> _awaiting = [];
    private readonly List<AIContent> _answers = [];

    internal ApprovalRun(TicketId ticketId, AgentSession session)
    {
        TicketId = ticketId;
        Session = session;
    }

    public TicketId TicketId { get; }

    public ReplyRunStatus Status => _awaiting.Count > 0 ? ReplyRunStatus.AwaitingReview : ReplyRunStatus.Completed;

    /// <summary>What a person must decide before the run can continue.</summary>
    public IReadOnlyList<ApprovalPrompt> PendingReviews => _awaiting.Values.Select(a => a.Prompt).ToList();

    /// <summary>The agent's last message to the operator (not the reply to the customer).</summary>
    public string FinalText { get; internal set; } = "";

    public int ApprovalRounds { get; internal set; }

    internal AgentSession Session { get; }

    internal void Await(ToolApprovalRequestContent request, ApprovalPrompt prompt) => _awaiting[prompt.CallId] = (request, prompt);

    internal bool TryTakeAwaiting(string callId, out ToolApprovalRequestContent request, out ApprovalPrompt prompt)
    {
        if (_awaiting.Remove(callId, out var entry))
        {
            (request, prompt) = entry;
            return true;
        }

        request = null!;
        prompt = null!;
        return false;
    }

    internal void Answer(AIContent answer) => _answers.Add(answer);

    internal List<AIContent> TakeAnswers()
    {
        var answers = _answers.ToList();
        _answers.Clear();
        return answers;
    }
}
