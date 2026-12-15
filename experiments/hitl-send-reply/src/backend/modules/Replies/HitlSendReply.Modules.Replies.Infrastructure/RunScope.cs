using HitlSendReply.Modules.Replies.Application.Abstractions.Approval;
using HitlSendReply.Modules.Replies.Application.Abstractions.Audit;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Agent;
using HitlSendReply.Modules.Replies.Infrastructure.InMemory;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Services;
using HitlSendReply.Modules.Replies.Domain.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HitlSendReply.Modules.Replies.Infrastructure;

/// <summary>
/// What one run is given when its scope opens: the ticket language, the judge and the clock. Set
/// by <see cref="Pipeline"/> before anything in the scope is resolved.
/// </summary>
public sealed class RunContext
{
    public Language Language { get; set; } = Language.En;

    public IReplyJudge? Judge { get; set; }

    public TimeSpan JudgeTimeout { get; set; } = TimeSpan.FromSeconds(20);

    public string? AuditPath { get; set; }

    public TimeProvider Clock { get; set; } = TimeProvider.System;
}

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
