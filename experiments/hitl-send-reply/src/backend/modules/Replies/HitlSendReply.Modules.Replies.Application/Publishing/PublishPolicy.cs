using HitlSendReply.Modules.Replies.Application.Abstractions.Approval;
using HitlSendReply.Modules.Replies.Application.Abstractions.Judge;
using HitlSendReply.Modules.Replies.Application.Abstractions.Outbox;
using HitlSendReply.Modules.Replies.Application.Abstractions.Tickets;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Application.Publishing;

/// <summary>
/// Runs the publishing rules on a send_reply call: loads the ticket and the reply history through the
/// ports, applies <see cref="PublishRules"/> (domain) and, when they pass, asks the judge within a time
/// limit. AutoSend requires every stage to pass. Any exception ends in NeedsHuman.
/// </summary>
public sealed class PublishPolicy(
    ITicketStore tickets,
    AgentPermissions permissions,
    IOutbox outbox,
    IReplyJudge judge,
    PublishPolicyOptions options,
    IReviewHistory? reviews = null)
{
    /// <summary>The rules a reviewer's own text must pass. Null when it passes.</summary>
    public PolicyDecision? CheckHumanEdit(ProposedReply request) =>
        PublishRules.CheckReviewerText(request, tickets.Find(request.TicketId), permissions, options.AgentName, History(request));

    public async Task<PolicyDecision> EvaluateAsync(ProposedReply request, CancellationToken cancellationToken = default)
    {
        try
        {
            var ticket = tickets.Find(request.TicketId);
            if (PublishRules.CheckDraft(request, ticket, permissions, options.AgentName, History(request)) is { } decision)
            {
                return decision;
            }

            return PublishRules.AfterJudge(await EvaluateWithTimeoutAsync(request.Text, ticket!, cancellationToken));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return PolicyDecision.Human(PolicyStage.Error, $"Judge timed out after {options.JudgeTimeout.TotalSeconds:0.##}s.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return PolicyDecision.Human(PolicyStage.Error, $"Policy could not complete: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private ReplyHistory History(ProposedReply request) => ReplyHistory.Create(
        outbox.HasSent(request.Key),
        reviews?.WasRejected(request.Key) == true,
        reviews?.HasRejection(request.TicketId) == true);

    private async Task<JudgeSignal> EvaluateWithTimeoutAsync(string text, Ticket ticket, CancellationToken cancellationToken)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(options.JudgeTimeout);
        // One judge today. Additional layers compose behind IReplyJudge (escalate if any escalates),
        // so this call site and the decision order stay the same.
        return await judge.EvaluateAsync(text, ticket, cts.Token).WaitAsync(cts.Token);
    }
}
