using System.Collections.Concurrent;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Replies.Application.Publishing.EvaluateReply;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Infrastructure.Agent;

/// <summary>
/// The policy as the agent sees it. The framework asks twice about the same call (the auto-approval
/// rule, then the runner), so each proposed send is evaluated once, memoized by call id and exact
/// text: both see the same decision and the judge is not called twice.
/// </summary>
public sealed class ReplyGate(ICommandHandler<EvaluateReplyCommand, PolicyDecision> evaluate, TicketId? runTicketId = null)
{
    private readonly ConcurrentDictionary<string, Lazy<Task<PolicyDecision>>> _decisions = new();

    /// <param name="request">Null when the agent's call did not carry a ticket id and a text.</param>
    public Task<PolicyDecision> EvaluateAsync(string callId, ProposedReply? request, CancellationToken cancellationToken = default)
    {
        var reply = OnRunTicket(request);

        return _decisions.GetOrAdd(
            CacheKey(callId, reply),
            _ => new Lazy<Task<PolicyDecision>>(() => EvaluateCoreAsync(callId, reply, cancellationToken))).Value;
    }

    // The model may write the run's ticket as "t-1001 ": the reply is evaluated, and authorized,
    // under the ticket id the stores know. A reply to any other ticket is evaluated as written.
    private ProposedReply? OnRunTicket(ProposedReply? request) =>
        request is not null && runTicketId is { } own && own.Matches(request.TicketId)
            ? ProposedReply.Create(own, request.Text)
            : request;

    // Call id plus the exact arguments: a reused call id with different text is a different decision.
    private static string CacheKey(string callId, ProposedReply? request) =>
        request is null ? $"{callId}|invalid" : $"{callId}|{request.Key.TicketId}|{request.Key.TextHash}";

    private async Task<PolicyDecision> EvaluateCoreAsync(string callId, ProposedReply? request, CancellationToken cancellationToken) =>
        (await evaluate.Handle(new EvaluateReplyCommand(callId, request), cancellationToken)).Value;
}
