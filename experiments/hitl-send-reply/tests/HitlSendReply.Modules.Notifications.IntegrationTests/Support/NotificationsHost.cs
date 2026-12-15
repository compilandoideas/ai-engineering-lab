using HitlSendReply.Common.Application;
using HitlSendReply.Common.Application.EventBus;
using HitlSendReply.Common.Infrastructure;
using HitlSendReply.Modules.Notifications.Domain.Abstractions.Gateway;
using HitlSendReply.Modules.Notifications.Infrastructure;
using HitlSendReply.Modules.Notifications.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Testcontainers.PostgreSql;
using Xunit;

namespace HitlSendReply.Modules.Notifications.IntegrationTests.Support;

/// <summary>
/// One Postgres container (Testcontainers) and a host wired like the API on it: the Notifications
/// module, Wolverine with its outbox and inbox in the database, <see cref="FakeMailServer"/> as the
/// mail server and this assembly's handlers standing in for Replies. Image from
/// TESTCONTAINERS_POSTGRES_IMAGE (default postgres:17), for registries that rate-limit.
/// </summary>
public sealed class NotificationsHost : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres =
        new PostgreSqlBuilder(Environment.GetEnvironmentVariable("TESTCONTAINERS_POSTGRES_IMAGE") ?? "postgres:17").Build();

    private IHost? _host;

    internal IServiceProvider Services => _host!.Services;

    internal FakeMailServer MailServer => Services.GetRequiredService<FakeMailServer>();

    internal DeliveryOutcomes Outcomes => Services.GetRequiredService<DeliveryOutcomes>();

    internal IDbContextFactory<NotificationsDbContext> Contexts => Services.GetRequiredService<IDbContextFactory<NotificationsDbContext>>();

    public async Task InitializeAsync()
    {
        if (new DockerFactAttribute().Skip is not null)
        {
            return;
        }

        await _postgres.StartAsync();
        var connectionString = _postgres.GetConnectionString();

        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = Environments.Development });
        builder.Configuration.AddInMemoryCollection(
            new Dictionary<string, string?> { [$"ConnectionStrings:{DependencyInjection.DatabaseName}"] = connectionString });
        builder.Services.AddSingleton<FakeMailServer>();
        builder.Services.AddSingleton<IEmailSender>(sp => sp.GetRequiredService<FakeMailServer>());
        builder.Services.AddSingleton<DeliveryOutcomes>();
        builder.Services.AddApplication([Application.AssemblyReference.Assembly]);
        builder.Services.AddInfrastructure(
            [Presentation.AssemblyReference.Assembly, typeof(NotificationsHost).Assembly],
            connectionString);
        builder.Services.AddNotificationsModule(builder.Configuration);
        _host = builder.Build();

        await _host.Services.PrepareNotificationsDatabaseAsync();
        await _host.StartAsync();
    }

    /// <summary>Publishes an event the way a module does, outside any transaction.</summary>
    internal async Task PublishAsync<T>(T integrationEvent)
        where T : IIntegrationEvent
    {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IEventBus>().PublishAsync(integrationEvent);
    }

    /// <summary>Polls until the condition holds; false if it does not within the timeout.</summary>
    internal static async Task<bool> EventuallyAsync(Func<Task<bool>> condition, TimeSpan? timeout = null)
    {
        var until = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(20));
        while (DateTime.UtcNow < until)
        {
            if (await condition())
            {
                return true;
            }

            await Task.Delay(100);
        }

        return false;
    }

    public async Task DisposeAsync()
    {
        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }

        if (new DockerFactAttribute().Skip is null)
        {
            await _postgres.DisposeAsync();
        }
    }
}
