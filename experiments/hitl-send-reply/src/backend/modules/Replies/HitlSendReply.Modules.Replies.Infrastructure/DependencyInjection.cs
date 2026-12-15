using HitlSendReply.Modules.Replies.Application.Abstractions.Approval;
using HitlSendReply.Modules.Replies.Application.Abstractions.Audit;
using HitlSendReply.Modules.Replies.Application.Abstractions.Runs;
using HitlSendReply.Modules.Replies.Application.Abstractions.Sessions;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Services;
using HitlSendReply.Modules.Replies.Domain.Services;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Agent;
using HitlSendReply.Modules.Replies.Infrastructure.Approval;
using HitlSendReply.Modules.Replies.Infrastructure.Audit;
using HitlSendReply.Modules.Replies.Infrastructure.Llm;
using HitlSendReply.Modules.Replies.Infrastructure.Gateway;
using HitlSendReply.Modules.Replies.Infrastructure.Repositories;
using HitlSendReply.Modules.Replies.Infrastructure.Runs;
using HitlSendReply.Modules.Replies.Infrastructure.Sessions;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Gateway;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Judge;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace HitlSendReply.Modules.Replies.Infrastructure;

/// <summary>The Replies module's registration: what lives for the process and what lives for one run.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Everything the Replies module needs besides its handlers (AddApplication scans those): the state
    /// its use cases share for the life of the process, and the adapters behind its ports.
    /// </summary>
    public static IServiceCollection AddRepliesModule(this IServiceCollection services)
    {
        // Runs are in memory: the repository, the runs this process drives, the inbound email log, the matcher.
        services.AddSingleton<IRunRepository, InMemoryRunRepository>();
        services.AddSingleton<IActiveRuns, InMemoryActiveRuns>();
        services.AddSingleton<IInboundEmailLog, InMemoryInboundEmailLog>();
        services.AddSingleton<ITicketMatcher, TicketMatcher>();

        // Models from the "Llm" configuration section (OPENAI_API_KEY as fallback), sample tickets, MAF runs.
        services.AddOptions<LlmOptions>()
            .BindConfiguration(LlmOptions.SectionName)
            .Validate(
                options => options.Judge.ToLowerInvariant() is "simple" or "rubric",
                "Llm:Judge must be simple or rubric.")
            .ValidateOnStart();
        services.AddSingleton(sp => new LiveModels(LlmSettings.From(
            sp.GetRequiredService<IOptions<LlmOptions>>().Value,
            sp.GetRequiredService<IConfiguration>()["OPENAI_API_KEY"])));
        services.AddSingleton<ITicketDirectory, SampleTicketDirectory>();
        services.AddSingleton<IRunSessionFactory, RunSessionFactory>();

        // Each run gets its own scope: tickets, reply gateway, ledger, audit, review history and policy.
        services.AddRunScope();

        return services;
    }

    /// <summary>
    /// Each run is isolated: one DI scope per run, so its tickets, reply gateway, ledger, audit and review
    /// history are its own, and the publishing handlers resolve them like any other use case.
    /// </summary>
    public static IServiceCollection AddRunScope(this IServiceCollection services)
    {
        services.AddScoped<RunContext>();
        services.AddScoped<ITicketRepository>(sp => SampleTickets.Store(Context(sp).Language));
        services.AddScoped<IReplyGateway>(sp => new InMemoryReplyGateway(Context(sp).Clock));
        services.AddScoped<IApprovalLedger, InMemoryApprovalLedger>();
        services.AddScoped<IAuditLog>(sp => new InMemoryAuditLog(Context(sp).Clock, Context(sp).AuditPath));
        services.AddScoped<IReviewHistory, InMemoryReviewHistory>();
        services.AddScoped<IReplyJudge>(sp => Context(sp).Judge
            ?? throw new InvalidOperationException("The run's judge was not set: open runs through Pipeline."));
        services.AddScoped<IPublishPolicy>(sp => new PublishPolicy(
            sp.GetRequiredService<ITicketRepository>(),
            AgentPermissions.EmailOnly(SupportAgent.AgentName),
            sp.GetRequiredService<IReplyGateway>(),
            sp.GetRequiredService<IReplyJudge>(),
            new PublishPolicyOptions(SupportAgent.AgentName, Context(sp).JudgeTimeout),
            sp.GetRequiredService<IReviewHistory>()));

        return services;
    }

    private static RunContext Context(IServiceProvider sp) => sp.GetRequiredService<RunContext>();
}
