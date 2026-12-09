using HitlSendReply.Modules.Replies.Application.Runs;
using HitlSendReply.Modules.Replies.Application.Runs.ReceiveInboundEmail;
using Microsoft.Extensions.DependencyInjection;

namespace HitlSendReply.Modules.Replies.Application;

public static class RepliesApplicationConfiguration
{
    /// <summary>The state the Replies handlers share for the life of the process (runs are in memory).</summary>
    public static IServiceCollection AddRepliesApplication(this IServiceCollection services)
    {
        services.AddSingleton<RunStore>();
        services.AddSingleton<InboundEmailLog>();
        services.AddSingleton<TicketMatcher>();

        return services;
    }
}
