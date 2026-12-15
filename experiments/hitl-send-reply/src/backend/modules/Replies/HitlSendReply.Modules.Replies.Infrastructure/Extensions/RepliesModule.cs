using HitlSendReply.Modules.Replies.Application.Abstractions.Runs;
using HitlSendReply.Modules.Replies.Application.Abstractions.Sessions;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Infrastructure.Llm;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Services;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Services;
using HitlSendReply.Modules.Replies.Infrastructure.Repositories;
using HitlSendReply.Modules.Replies.Infrastructure.Sessions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace HitlSendReply.Modules.Replies.Infrastructure.Extensions;

public static class RepliesModule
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

        // Each run gets its own scope: tickets, outbox, ledger, audit, review history and policy.
        services.AddRunScope();

        return services;
    }
}
