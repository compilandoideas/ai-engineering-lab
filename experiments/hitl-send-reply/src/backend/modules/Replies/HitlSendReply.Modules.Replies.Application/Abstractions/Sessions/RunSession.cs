using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Application.Abstractions.Agent;
using HitlSendReply.Modules.Replies.Application.Abstractions.Audit;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Gateway;

namespace HitlSendReply.Modules.Replies.Application.Abstractions.Sessions;

/// <summary>
/// One isolated instance of the system for one run: its id, its agent and what it delivered and
/// recorded. Mode says whether a real model drafts (Live) or a designed case plays the agent (Scenario).
/// </summary>
public sealed class RunSession(
    RunId runId,
    IReplyAgent agent,
    IReplyGateway gateway,
    IAuditLog audit,
    RunMode mode,
    int? scenario = null,
    IModelUsageMeter? usage = null,
    RunProvenance? provenance = null)
{
    /// <summary>The run's id: its stores keep their rows under it.</summary>
    public RunId RunId { get; } = runId;

    public IReplyAgent Agent { get; } = agent;

    public IReplyGateway Gateway { get; } = gateway;

    public IAuditLog Audit { get; } = audit;

    public RunMode Mode { get; } = mode;

    /// <summary>What this run asked of the models; null when no real model answers.</summary>
    public IModelUsageMeter? Usage { get; } = usage;

    /// <summary>Which models and which instructions answer in this run; null when no real model does.</summary>
    public RunProvenance? Provenance { get; } = provenance;

    /// <summary>The designed case that plays the agent, when Mode is Scenario.</summary>
    public int? Scenario { get; } = scenario;
}
