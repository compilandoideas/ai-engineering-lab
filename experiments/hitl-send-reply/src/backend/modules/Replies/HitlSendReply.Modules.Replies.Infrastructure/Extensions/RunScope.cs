using HitlSendReply.Modules.Replies.Application.Abstractions.Approval;
using HitlSendReply.Modules.Replies.Application.Abstractions.Audit;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Agent;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Services;
using HitlSendReply.Modules.Replies.Domain.Services;
using HitlSendReply.Modules.Replies.Infrastructure.Repositories;
using HitlSendReply.Modules.Replies.Infrastructure.Services;
using HitlSendReply.Modules.Replies.Infrastructure.Sessions;
using Microsoft.Extensions.DependencyInjection;

namespace HitlSendReply.Modules.Replies.Infrastructure.Extensions;

public static class RunScope
{
    /// <summary>
    /// Each run is isolated: one DI scope per run, so its tickets, outbox, ledger, audit and review
    /// history are its own, and the publishing handlers resolve them like any other use case.
    /// </summary>
    public static IServiceCollection AddRunScope(this IServiceCollection services)
    {
        services.AddScoped<RunContext>();
        services.AddScoped<ITicketRepository>(sp => SampleTickets.Store(Context(sp).Language));
        services.AddScoped<IOutbox>(sp => new InMemoryOutbox(Context(sp).Clock));
        services.AddScoped<IApprovalLedger, InMemoryApprovalLedger>();
        services.AddScoped<IAuditLog>(sp => new InMemoryAuditLog(Context(sp).Clock, Context(sp).AuditPath));
        services.AddScoped<IReviewHistory, InMemoryReviewHistory>();
        services.AddScoped<IReplyJudge>(sp => Context(sp).Judge
            ?? throw new InvalidOperationException("The run's judge was not set: open runs through Pipeline."));
        services.AddScoped<IPublishPolicy>(sp => new PublishPolicy(
            sp.GetRequiredService<ITicketRepository>(),
            AgentPermissions.EmailOnly(SupportAgent.AgentName),
            sp.GetRequiredService<IOutbox>(),
            sp.GetRequiredService<IReplyJudge>(),
            new PublishPolicyOptions(SupportAgent.AgentName, Context(sp).JudgeTimeout),
            sp.GetRequiredService<IReviewHistory>()));

        return services;
    }

    private static RunContext Context(IServiceProvider sp) => sp.GetRequiredService<RunContext>();
}
