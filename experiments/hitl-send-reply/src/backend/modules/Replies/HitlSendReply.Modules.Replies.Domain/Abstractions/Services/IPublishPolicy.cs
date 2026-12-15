using HitlSendReply.Modules.Replies.Domain.Publishing;

namespace HitlSendReply.Modules.Replies.Domain.Abstractions.Services;

/// <summary>Decides what happens to a proposed reply: send it, ask a person, or block it.</summary>
public interface IPublishPolicy
{
    /// <summary>The rules a reviewer's own text must pass. Null when it passes.</summary>
    Task<PolicyDecision?> CheckHumanEditAsync(ProposedReply request, CancellationToken cancellationToken = default);

    Task<PolicyDecision> EvaluateAsync(ProposedReply request, CancellationToken cancellationToken = default);
}
