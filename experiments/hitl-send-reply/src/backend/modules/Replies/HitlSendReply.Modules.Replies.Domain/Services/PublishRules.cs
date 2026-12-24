using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Domain.Publishing;

namespace HitlSendReply.Modules.Replies.Domain.Services;

/// <summary>
/// The deterministic publishing rules. Order: ticket → permissions → duplicate → prior rejection → facts → handoff.
/// Pure: the caller loads the ticket and the history. Rules can block or escalate; the judge, which needs a
/// model, runs after them in the application and can only escalate.
/// </summary>
public static class PublishRules
{
    /// <summary>An agent's draft. Null when every rule passes: the judge decides.</summary>
    public static PolicyDecision? CheckDraft(
        ProposedReply request, Ticket? ticket, AgentPermissions permissions, string agentName, ReplyHistory history)
    {
        if (CheckTicketAndHistory(request, ticket, permissions, agentName, history) is { } stop)
        {
            return stop;
        }

        // Observed with a real model: after a rejection the agent sometimes rewrote toward the
        // reason and the rewrite auto-sent, so no human saw the final text. Not any more.
        if (history.TicketHasRejection)
        {
            return PolicyDecision.Human(PolicyStage.PriorRejection,
                "A reviewer rejected an earlier draft on this ticket; the rewrite needs a human too.");
        }

        if (string.IsNullOrWhiteSpace(request.Text))
        {
            return PolicyDecision.Block(PolicyStage.Facts, "Empty reply.");
        }

        var facts = FactChecker.Check(request.Text, ticket!.Orders, ticket.Language);
        if (!facts.Verified)
        {
            return PolicyDecision.Human(PolicyStage.Facts, string.Join(" ", facts.Issues));
        }

        // Observed with a real model: told to hand refunds to a teammate, the agent wrote "a teammate
        // will review your request", the judge saw nothing wrong and the reply auto-sent, so the
        // promised person never heard of the case. A promised follow-up puts the case before one.
        // Read with line breaks as spaces, as the fact checker does: a break inside the promise must not hide it.
        return ClaimPatterns.For(ticket.Language).Handoff.IsMatch(ClaimPatterns.Normalize(request.Text))
            ? PolicyDecision.Human(PolicyStage.Handoff, "The reply promises that a person will follow up; a person must take the case.")
            : null;
    }

    /// <summary>
    /// A reviewer's own text: the same rules except the ticket's earlier rejections, and a wrong fact blocks
    /// instead of escalating (a person is already looking). No judge: a person wrote it and answers for it.
    /// Null when it passes.
    /// </summary>
    public static PolicyDecision? CheckReviewerText(
        ProposedReply request, Ticket? ticket, AgentPermissions permissions, string agentName, ReplyHistory history)
    {
        if (CheckTicketAndHistory(request, ticket, permissions, agentName, history) is { } stop)
        {
            return stop;
        }

        if (string.IsNullOrWhiteSpace(request.Text))
        {
            return PolicyDecision.Block(PolicyStage.Facts, "Empty reply.");
        }

        var facts = FactChecker.Check(request.Text, ticket!.Orders, ticket.Language);
        return facts.Verified ? null : PolicyDecision.Block(PolicyStage.Facts, string.Join(" ", facts.Issues));
    }

    /// <summary>The judge's signal once every rule passed: it can only escalate.</summary>
    public static PolicyDecision AfterJudge(JudgeSignal signal) =>
        signal.Escalate
            ? PolicyDecision.Human(PolicyStage.Judge, $"Judge escalated ({signal.Category}): {signal.Rationale}")
            : PolicyDecision.Auto("Permissions, duplicate and facts verified; judge raised nothing.");

    private static PolicyDecision? CheckTicketAndHistory(
        ProposedReply request, Ticket? ticket, AgentPermissions permissions, string agentName, ReplyHistory history)
    {
        if (ticket is null)
        {
            return PolicyDecision.Block(PolicyStage.Ticket, $"Ticket '{request.TicketId}' does not exist.");
        }

        if (ticket.IsClosed)
        {
            return PolicyDecision.Block(PolicyStage.Ticket, $"Ticket {ticket.Id} is closed.");
        }

        if (!permissions.CanReply(agentName, ticket.Channel))
        {
            return PolicyDecision.Block(PolicyStage.Permissions, $"Agent '{agentName}' is not allowed to reply on {ticket.Channel}.");
        }

        if (history.AlreadySent)
        {
            return PolicyDecision.Block(PolicyStage.Duplicate, "This exact text was already sent on this ticket.");
        }

        if (history.TextRejected)
        {
            return PolicyDecision.Block(PolicyStage.PriorRejection, "A reviewer already rejected this exact text.");
        }

        return null;
    }
}
