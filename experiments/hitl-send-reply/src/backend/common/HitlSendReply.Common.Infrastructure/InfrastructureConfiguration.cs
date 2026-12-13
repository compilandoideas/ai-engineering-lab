using System.Reflection;
using HitlSendReply.Common.Application.EventBus;
using HitlSendReply.Common.Infrastructure.EventBus;
using Microsoft.Extensions.DependencyInjection;

namespace HitlSendReply.Common.Infrastructure;

public static class InfrastructureConfiguration
{
    /// <summary>
    /// Registers the event bus and the integration event handlers of every module. The host passes the
    /// assemblies that consume other modules' events: each module's Presentation.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, Assembly[] consumerAssemblies)
    {
        services.AddSingleton<IEventBus, InProcessEventBus>();

        services.Scan(scan => scan.FromAssemblies(consumerAssemblies)
            .AddClasses(classes => classes.AssignableTo(typeof(IIntegrationEventHandler<>)), publicOnly: false)
                .AsImplementedInterfaces()
                .WithScopedLifetime());

        return services;
    }
}
