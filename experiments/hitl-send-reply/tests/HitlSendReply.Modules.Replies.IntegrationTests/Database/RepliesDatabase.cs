using HitlSendReply.Common.Application;
using HitlSendReply.Common.Infrastructure;
using HitlSendReply.Modules.Replies.Infrastructure;
using HitlSendReply.Modules.Replies.Infrastructure.Database;
using HitlSendReply.Modules.Replies.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Testcontainers.PostgreSql;
using Xunit;

namespace HitlSendReply.Modules.Replies.IntegrationTests.Database;

/// <summary>
/// One Postgres container (Testcontainers) for the store tests, migrated the way the API migrates it,
/// and a host wired like the API on it: the Replies module with the handlers of the events it listens
/// to, Wolverine with its outbox in the database, and <see cref="RecordReplySent"/> standing in for
/// another module. Image from
/// TESTCONTAINERS_POSTGRES_IMAGE (default postgres:17), for registries that rate-limit.
/// </summary>
public sealed class RepliesDatabase : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres =
        new PostgreSqlBuilder(Environment.GetEnvironmentVariable("TESTCONTAINERS_POSTGRES_IMAGE") ?? "postgres:17").Build();

    private IHost? _host;

    internal string ConnectionString => _postgres.GetConnectionString();

    internal IDbContextFactory<RepliesDbContext> Contexts { get; private set; } = null!;

    /// <summary>The host's services: the Postgres stores, the dispatcher and Wolverine.</summary>
    internal IServiceProvider Services => _host!.Services;

    internal ReceivedReplies Received => Services.GetRequiredService<ReceivedReplies>();

    public async Task InitializeAsync()
    {
        if (new DockerFactAttribute().Skip is not null)
        {
            return;
        }

        await _postgres.StartAsync();

        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = Environments.Development });
        builder.Configuration.AddInMemoryCollection(
            new Dictionary<string, string?> { [$"ConnectionStrings:{DependencyInjection.DatabaseName}"] = ConnectionString });
        builder.Services.AddSingleton<ReceivedReplies>();
        builder.Services.AddApplication([Application.AssemblyReference.Assembly]);
        builder.Services.AddInfrastructure([typeof(RepliesDatabase).Assembly, Presentation.AssemblyReference.Assembly], ConnectionString);
        builder.Services.AddRepliesModule(builder.Configuration);
        _host = builder.Build();

        await _host.Services.PrepareRepliesDatabaseAsync();
        await _host.StartAsync();
        Contexts = _host.Services.GetRequiredService<IDbContextFactory<RepliesDbContext>>();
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
