using HitlSendReply.Common.Infrastructure.Health;
using HitlSendReply.Modules.Notifications.Domain.Abstractions.Gateway;
using HitlSendReply.Modules.Notifications.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Notifications.Infrastructure.Database;
using HitlSendReply.Modules.Notifications.Infrastructure.Gateway;
using HitlSendReply.Modules.Notifications.Infrastructure.Recovery;
using HitlSendReply.Modules.Notifications.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace HitlSendReply.Modules.Notifications.Infrastructure;

/// <summary>The Notifications module's registration: its store and its mail server.</summary>
public static class DependencyInjection
{
    /// <summary>The connection string of the shared database; this module keeps its tables in its own schema.</summary>
    public const string DatabaseName = "hitl";

    /// <summary>The connection string of the mail server (Mailpit in Aspire).</summary>
    public const string MailServerName = "mailpit";

    /// <summary>
    /// Everything the Notifications module needs besides its handlers (AddApplication scans those).
    /// With the "hitl" connection string the deliveries are in Postgres, and with "mailpit" they go out
    /// over SMTP; without them (tests) both stay in memory. A sender registered before wins.
    /// </summary>
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);

        if (configuration.GetConnectionString(DatabaseName) is { Length: > 0 } connectionString)
        {
            services.AddDbContextFactory<NotificationsDbContext>(options => Configure(options, connectionString));
            services.AddDatabaseHealthCheck<NotificationsDbContext>("notifications-db");
            services.TryAddSingleton<IDeliveryRepository, DeliveryRepository>();
            // Only with a database: in memory nothing outlives the process that claimed a delivery.
            services.AddSingleton<AbandonedDeliveries>();
            services.AddHostedService(sp => sp.GetRequiredService<AbandonedDeliveries>());
        }

        services.TryAddSingleton<IDeliveryRepository, InMemoryDeliveryRepository>();

        services.AddOptions<SmtpOptions>()
            .BindConfiguration(SmtpOptions.SectionName)
            .Configure(options =>
            {
                if (configuration.GetConnectionString(MailServerName) is { Length: > 0 } mailServer)
                    options.UseConnectionString(mailServer);
            });

        if (configuration.GetConnectionString(MailServerName) is { Length: > 0 }
            || configuration[$"{SmtpOptions.SectionName}:{nameof(SmtpOptions.Host)}"] is { Length: > 0 })
        {
            services.TryAddSingleton<IEmailSender, SmtpEmailSender>();
            services.AddHealthChecks().AddCheck<MailServerHealthCheck>("mail-server", tags: ["ready"]);
        }

        services.TryAddSingleton<IEmailSender, InMemoryEmailSender>();

        return services;
    }

    /// <summary>Applies this module's migrations on start (its schema). Nothing to do without a database.</summary>
    public static async Task PrepareNotificationsDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        if (services.GetService<IDbContextFactory<NotificationsDbContext>>() is not { } contexts)
            return;

        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await db.Database.MigrateAsync(cancellationToken);
    }

    /// <summary>Removes every delivery. For a demo only. Nothing to do without a database.</summary>
    public static async Task ResetNotificationsDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        if (services.GetService<IDbContextFactory<NotificationsDbContext>>() is not { } contexts)
            return;

        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await db.Deliveries.ExecuteDeleteAsync(cancellationToken);
    }

    /// <summary>Npgsql in snake_case, with the migration history inside the module's schema.</summary>
    internal static DbContextOptionsBuilder Configure(DbContextOptionsBuilder options, string connectionString) =>
        options
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, NotificationsDbContext.Schema))
            .UseSnakeCaseNamingConvention();
}
