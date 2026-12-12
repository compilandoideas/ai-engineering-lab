namespace HitlSendReply.Modules.Replies.Application.Abstractions;

/// <summary>
/// One isolated instance of the system for one run: its agent and what it delivered and recorded.
/// Mode says whether a real model drafts (Live) or a designed case plays the agent (Scenario).
/// </summary>
public sealed record RunSession(IReplyAgent Agent, IOutbox Outbox, IAuditLog Audit, RunSessionMode Mode, int? Scenario = null);
