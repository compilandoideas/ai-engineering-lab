using HitlSendReply.Modules.Replies.Infrastructure;
using HitlSendReply.Modules.Replies.Infrastructure.Database;
using HitlSendReply.Modules.Replies.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using Xunit;

namespace HitlSendReply.Modules.Replies.IntegrationTests.Database;

/// <summary>
/// One Postgres container (Testcontainers) for the store tests, migrated the way the API migrates it.
/// Image from TESTCONTAINERS_POSTGRES_IMAGE (default postgres:17), for registries that rate-limit.
/// </summary>
public sealed class RepliesDatabase : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres =
        new PostgreSqlBuilder(Environment.GetEnvironmentVariable("TESTCONTAINERS_POSTGRES_IMAGE") ?? "postgres:17").Build();

    internal IDbContextFactory<RepliesDbContext> Contexts { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        if (new DockerFactAttribute().Skip is not null)
        {
            return;
        }

        await _postgres.StartAsync();
        Contexts = new Factory(_postgres.GetConnectionString());
        await using var db = await Contexts.CreateDbContextAsync();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        if (new DockerFactAttribute().Skip is null)
        {
            await _postgres.DisposeAsync();
        }
    }

    private sealed class Factory(string connectionString) : IDbContextFactory<RepliesDbContext>
    {
        public RepliesDbContext CreateDbContext()
        {
            var options = new DbContextOptionsBuilder<RepliesDbContext>();
            DependencyInjection.Configure(options, connectionString);
            return new RepliesDbContext(options.Options);
        }
    }
}
