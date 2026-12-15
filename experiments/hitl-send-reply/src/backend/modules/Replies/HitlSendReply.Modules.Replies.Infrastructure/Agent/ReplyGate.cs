using System.Collections.Concurrent;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Replies.Application.Publishing.EvaluateReply;
using HitlSendReply.Modules.Replies.Domain.Publishing;

namespace HitlSendReply.Modules.Replies.Infrastructure.Agent;

/// <summary>
/// The policy as the agent sees it. The framework asks twice about the same call (the auto-approval
/// rule, then the runner), so each proposed send is evaluated once, memoized by call id and exact
/// text: both see the same decision and the judge is not called twice.
/// </summary>
public sealed class ReplyGate(ICommandHandler<EvaluateReplyCommand, PolicyDecision> evaluate)
{
    private readonly ConcurrentDictionary<string, Lazy<Task<PolicyDecision>>> _decisions = new();

    /// <param name="request">Null when the agent's call did not carry a ticket id and a text.</param>
    public Task<PolicyDecision> EvaluateAsync(string callId, ProposedReply? request, CancellationToken cancellationToken = default) =>
        _decisions.GetOrAdd(
            CacheKey(callId, request),
            _ => new Lazy<Task<PolicyDecision>>(() => EvaluateCoreAsync(callId, request, cancellationToken))).Value;

    // Call id plus the exact arguments: a reused call id with different text is a different decision.
    private static string CacheKey(string callId, ProposedReply? request) =>
        request is null ? $"{callId}|invalid" : $"{callId}|{request.Key.TicketId}|{request.Key.TextHash}";

    private async Task<PolicyDecision> EvaluateCoreAsync(string callId, ProposedReply? request, CancellationToken cancellationToken) =>
        (await evaluate.Handle(new EvaluateReplyCommand(callId, request), cancellationToken)).Value;
}
