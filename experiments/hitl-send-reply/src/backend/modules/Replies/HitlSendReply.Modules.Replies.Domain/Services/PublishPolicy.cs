using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Services;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Gateway;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Judge;

namespace HitlSendReply.Modules.Replies.Domain.Services;

/// <summary>
/// Runs the publishing rules on a send_reply call: loads the ticket and the reply history through the
/// ports, applies <see cref="PublishRules"/> (domain) and, when they pass, asks the judge within a time
/// limit. AutoSend requires every stage to pass. Any exception ends in NeedsHuman.
/// </summary>
public sealed class PublishPolicy(
    ITicketRepository tickets,
    AgentPermissions permissions,
    IReplyGateway gateway,
    IReplyJudge judge,
    PublishPolicyOptions options,
    IReviewHistory? reviews = null) : IPublishPolicy
{
    public async Task<PolicyDecision?> CheckHumanEditAsync(ProposedReply request, CancellationToken cancellationToken = default) =>
        PublishRules.CheckReviewerText(
            request,
            await tickets.FindAsync(request.TicketId, cancellationToken),
            permissions,
            options.AgentName,
            await HistoryAsync(request, cancellationToken));

    public async Task<PolicyDecision> EvaluateAsync(ProposedReply request, CancellationToken cancellationToken = default)
    {
        try
        {
            var ticket = await tickets.FindAsync(request.TicketId, cancellationToken);
            var history = await HistoryAsync(request, cancellationToken);
            if (PublishRules.CheckDraft(request, ticket, permissions, options.AgentName, history) is { } decision)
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

    private async Task<ReplyHistory> HistoryAsync(ProposedReply request, CancellationToken cancellationToken) => ReplyHistory.Create(
        await gateway.HasSentAsync(request.Key, cancellationToken),
        reviews is not null && await reviews.WasRejectedAsync(request.Key, cancellationToken),
        reviews is not null && await reviews.HasRejectionAsync(request.TicketId, cancellationToken));

    private async Task<JudgeSignal> EvaluateWithTimeoutAsync(string text, Ticket ticket, CancellationToken cancellationToken)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(options.JudgeTimeout);
        // One judge today. Additional layers compose behind IReplyJudge (escalate if any escalates),
        // so this call site and the decision order stay the same.
        return await judge.EvaluateAsync(text, ticket, cts.Token).WaitAsync(cts.Token);
    }
}
