using System.Reflection;
using HitlSendReply.Common.Application.EventBus;
using HitlSendReply.Common.Infrastructure.EventBus;
using JasperFx;
using JasperFx.CodeGeneration;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;
using Wolverine.ErrorHandling;
using Wolverine.EntityFrameworkCore;
using Wolverine.Postgresql;

namespace HitlSendReply.Common.Infrastructure;

public static class InfrastructureConfiguration
{
    /// <summary>The schema Wolverine keeps its outbox, inbox and dead letters in.</summary>
    public const string MessagingSchema = "wolverine";

    /// <summary>
    /// The pauses before each retry of a failed handler, growing. A module that counts its own attempts
    /// (Notifications gives up on an email after three) decides before these run out; after the last
    /// one the event goes to Wolverine's dead letters.
    /// </summary>
    public static readonly TimeSpan[] RetryCooldowns = [TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5)];

    /// <summary>
    /// Registers the event bus between modules (Wolverine) and the integration event handlers of every
    /// module. The host passes the assemblies that consume other modules' events (each module's
    /// Presentation) and, when there is one, the database: with it the outbox and inbox are durable in
    /// Postgres and a module publishes in the same transaction as its changes; without it (tests,
    /// evals) messages stay in memory.
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        Assembly[] consumerAssemblies,
        string? databaseConnectionString = null)
    {
        services.AddScoped<IEventBus, WolverineEventBus>();

        services.Scan(scan => scan.FromAssemblies(consumerAssemblies)
            .AddClasses(classes => classes.AssignableTo(typeof(IIntegrationEventHandler<>)), publicOnly: false)
                .AsImplementedInterfaces()
                .WithScopedLifetime());

        var handledEvents = consumerAssemblies
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type is { IsClass: true, IsAbstract: false })
            .SelectMany(type => type.GetInterfaces())
            .Where(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IIntegrationEventHandler<>))
            .Select(type => type.GetGenericArguments()[0])
            .Distinct()
            .ToList();

        services.AddWolverine(ExtensionDiscovery.ManualOnly, options =>
        {
            // Handlers are compiled at start (Roslyn) in every environment; a production build would
            // pre-generate them with "codegen write" and load them statically.
            options.UseRuntimeCompilation();
            options.CodeGeneration.TypeLoadMode = TypeLoadMode.Dynamic;

            // Wolverine sees only the adapters below, never a module's own handlers.
            options.Discovery.DisableConventionalDiscovery();

            foreach (var handled in handledEvents)
            {
                options.Discovery.IncludeType(typeof(IntegrationEventMessageHandler<>).MakeGenericType(handled));
            }

            // A handler that throws gets the same event again, after a pause.
            options.OnAnyException().RetryWithCooldown(RetryCooldowns);

            if (databaseConnectionString is { Length: > 0 })
            {
                options.PersistMessagesWithPostgresql(databaseConnectionString, MessagingSchema);
                options.UseEntityFrameworkCoreTransactions();
                options.Policies.AutoApplyTransactions();
                options.Policies.UseDurableLocalQueues();
                options.AutoBuildMessageStorageOnStartup = AutoCreate.CreateOrUpdate;
            }
        });

        return services;
    }
}
