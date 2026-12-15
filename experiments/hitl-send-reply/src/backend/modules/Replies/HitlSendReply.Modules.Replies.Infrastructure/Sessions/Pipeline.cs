using HitlSendReply.Common.Application;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Replies.Application;
using HitlSendReply.Modules.Replies.Application.Abstractions.Approval;
using HitlSendReply.Modules.Replies.Application.Abstractions.Audit;
using HitlSendReply.Modules.Replies.Application.Abstractions.Sessions;
using HitlSendReply.Modules.Replies.Application.Publishing.ApplyVerdict;
using HitlSendReply.Modules.Replies.Application.Publishing.CheckEdit;
using HitlSendReply.Modules.Replies.Application.Publishing.EvaluateReply;
using HitlSendReply.Modules.Replies.Application.Publishing.SendReply;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Agent;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Gateway;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Judge;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace HitlSendReply.Modules.Replies.Infrastructure.Sessions;

/// <summary>
/// Wires one isolated instance of the system for one run: a DI scope of its own (in-memory stores,
/// policy, publishing handlers) and the agent on Microsoft Agent Framework. Exposes what the API and the tests look at.
/// </summary>
public sealed class Pipeline
{
    public required ITicketRepository Tickets { get; init; }
    public required IReplyGateway Gateway { get; init; }
    public required IAuditLog Audit { get; init; }
    public required SupportTools Tools { get; init; }
    public required SupportRunner Runner { get; init; }

    /// <summary>The run as the application sees it: the agent behind its port and what it recorded.</summary>
    public RunSession Session(RunSessionMode mode, int? scenario = null) => new(Runner, Gateway, Audit, mode, scenario);

    // Tests, evals and the CLI open runs without a host: one container for all of them, a scope per run.
    private static readonly Lazy<ServiceProvider> Standalone = new(() => new ServiceCollection()
        .AddLogging()
        .AddApplication([AssemblyReference.Assembly])
        .AddRunScope()
        .BuildServiceProvider());

    /// <param name="scopes">The host's container; null outside a host.</param>
    public static Pipeline Create(
        IChatClient agentModel,
        IReplyJudge judge,
        IHumanApprover? human,
        Language language = Language.En,
        TimeSpan? judgeTimeout = null,
        string? auditPath = null,
        TimeProvider? clock = null,
        Func<ToolApprovalRequestContent, bool, string, AIContent>? createResponse = null,
        bool disableApprovalResponseBinding = false,
        IServiceScopeFactory? scopes = null)
    {
        var run = (scopes ?? Standalone.Value.GetRequiredService<IServiceScopeFactory>()).CreateScope().ServiceProvider;
        var context = run.GetRequiredService<RunContext>();
        context.Language = language;
        context.Judge = judge;
        context.JudgeTimeout = judgeTimeout ?? context.JudgeTimeout;
        context.AuditPath = auditPath;
        context.Clock = clock ?? TimeProvider.System;

        var tickets = run.GetRequiredService<ITicketRepository>();
        var gate = new ReplyGate(run.GetRequiredService<ICommandHandler<EvaluateReplyCommand, PolicyDecision>>());
        var tools = new SupportTools(tickets, run.GetRequiredService<ICommandHandler<SendReplyCommand, string>>());
        var agent = SupportAgent.Create(agentModel, tools, gate, disableApprovalResponseBinding);
        var checkEdit = run.GetRequiredService<IQueryHandler<CheckEditQuery, HumanVerdict>>();
        var applyVerdict = run.GetRequiredService<ICommandHandler<ApplyVerdictCommand, AgentAnswer>>();
        var runner = createResponse is null
            ? new SupportRunner(agent, gate, checkEdit, applyVerdict, tickets, human)
            : new SupportRunner(agent, gate, checkEdit, applyVerdict, tickets, human) { CreateResponse = createResponse };

        return new Pipeline
        {
            Tickets = tickets,
            Gateway = run.GetRequiredService<IReplyGateway>(),
            Audit = run.GetRequiredService<IAuditLog>(),
            Tools = tools,
            Runner = runner,
        };
    }
}
