using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace HitlSendReply.Common.Infrastructure.Health;

/// <summary>
/// Whether a module can reach its database, for /health. It opens a connection and nothing else:
/// no query, no migration check. Unhealthy when it cannot, so whoever waits for this host (Aspire,
/// a load balancer) does not send it work it would fail.
/// </summary>
public sealed class DatabaseHealthCheck<TContext>(IDbContextFactory<TContext> contexts) : IHealthCheck
    where TContext : DbContext
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var db = await contexts.CreateDbContextAsync(cancellationToken);

            return await db.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("The database does not answer.");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The kind of error only: the message may carry the host or the user of the connection string.
            return HealthCheckResult.Unhealthy($"The database does not answer ({exception.GetType().Name}).");
        }
    }
}

public static class DatabaseHealthCheckExtensions
{
    /// <summary>Adds a module's database to /health under <paramref name="name"/> (for example "orders-db").</summary>
    public static IServiceCollection AddDatabaseHealthCheck<TContext>(this IServiceCollection services, string name)
        where TContext : DbContext
    {
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck<TContext>>(name, tags: ["ready"]);

        return services;
    }
}
