using HitlSendReply.Modules.Replies.Application.Abstractions.Agent;
using HitlSendReply.Modules.Replies.Application.Abstractions.Audit;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Services;

namespace HitlSendReply.Modules.Replies.Application.Abstractions.Sessions;

/// <summary>
/// One isolated instance of the system for one run: its agent and what it delivered and recorded.
/// Mode says whether a real model drafts (Live) or a designed case plays the agent (Scenario).
/// </summary>
public sealed class RunSession(IReplyAgent agent, IOutbox outbox, IAuditLog audit, RunSessionMode mode, int? scenario = null)
{
    public IReplyAgent Agent { get; } = agent;

    public IOutbox Outbox { get; } = outbox;

    public IAuditLog Audit { get; } = audit;

    public RunSessionMode Mode { get; } = mode;

    /// <summary>The designed case that plays the agent, when Mode is Scenario.</summary>
    public int? Scenario { get; } = scenario;
}
