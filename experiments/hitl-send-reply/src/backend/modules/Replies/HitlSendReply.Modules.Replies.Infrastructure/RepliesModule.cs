using HitlSendReply.Modules.Replies.Application.Abstractions.Sessions;
using HitlSendReply.Modules.Replies.Application.Abstractions.Tickets;
using HitlSendReply.Modules.Replies.Application.Runs;
using HitlSendReply.Modules.Replies.Infrastructure.InMemory;
using HitlSendReply.Modules.Replies.Infrastructure.Llm;
using Microsoft.Extensions.DependencyInjection;

namespace HitlSendReply.Modules.Replies.Infrastructure;

public static class RepliesModule
{
    /// <summary>
    /// Everything the Replies module needs besides its handlers (AddApplication scans those): the state
    /// its use cases share for the life of the process, and the adapters behind its ports.
    /// </summary>
    public static IServiceCollection AddRepliesModule(this IServiceCollection services)
    {
        // Runs are in memory: one store, one inbound email log and one matcher for the process.
        services.AddSingleton<RunStore>();
        services.AddSingleton<InboundEmailLog>();
        services.AddSingleton<TicketMatcher>();

        // Models from the environment, sample tickets, MAF runs.
        services.AddSingleton(_ => new LiveModels(LlmSettings.FromEnvironment()));
        services.AddSingleton<ITicketDirectory, SampleTicketDirectory>();
        services.AddSingleton<IRunSessionFactory, RunSessionFactory>();

        return services;
    }
}
