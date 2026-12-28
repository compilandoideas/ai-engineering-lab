using HitlSendReply.Modules.Orders.Infrastructure;
using HitlSendReply.Modules.Orders.Infrastructure.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace HitlSendReply.Modules.Orders.IntegrationTests.Support;

/// <summary>
/// The API host on one Postgres container (Testcontainers): every module migrates its own schema on
/// start, as in Aspire. Image from TESTCONTAINERS_POSTGRES_IMAGE (default postgres:17), for
/// registries that rate-limit. No model key and no mail server: the agent is scripted and emails stay in memory.
/// </summary>
public sealed class OrdersApi : WebApplicationFactory<HitlSendReply.Api.ApiMarker>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres =
        new PostgreSqlBuilder(Environment.GetEnvironmentVariable("TESTCONTAINERS_POSTGRES_IMAGE") ?? "postgres:17").Build();

    internal IDbContextFactory<OrdersDbContext> Contexts => Services.GetRequiredService<IDbContextFactory<OrdersDbContext>>();

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting($"ConnectionStrings:{DependencyInjection.DatabaseName}", _postgres.GetConnectionString());

    /// <summary>Stops the database under the running API, to see what the API says without it.</summary>
    internal Task StopDatabaseAsync() => _postgres.StopAsync();

    public async Task InitializeAsync()
    {
        if (new DockerFactAttribute().Skip is null)
            await _postgres.StartAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();

        if (new DockerFactAttribute().Skip is null)
            await _postgres.DisposeAsync();
    }
}
