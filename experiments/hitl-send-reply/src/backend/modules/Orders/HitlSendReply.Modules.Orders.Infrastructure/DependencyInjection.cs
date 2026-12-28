using HitlSendReply.Common.Infrastructure.Health;
using HitlSendReply.Modules.Orders.Infrastructure.Seeding;
using HitlSendReply.Modules.Orders.PublicApi;
using HitlSendReply.Modules.Orders.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Orders.Infrastructure.Catalog;
using HitlSendReply.Modules.Orders.Infrastructure.Database;
using HitlSendReply.Modules.Orders.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace HitlSendReply.Modules.Orders.Infrastructure;

/// <summary>The Orders module's registration: its stores.</summary>
public static class DependencyInjection
{
    /// <summary>The connection string of the shared database; this module keeps its tables in its own schema.</summary>
    public const string DatabaseName = "hitl";

    /// <summary>
    /// Everything the Orders module needs besides its handlers (AddApplication scans those). With the
    /// "hitl" connection string customers and orders are in Postgres; without it (tests) they stay
    /// in memory, starting with the samples.
    /// </summary>
    public static IServiceCollection AddOrdersModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);

        if (configuration.GetConnectionString(DatabaseName) is { Length: > 0 } connectionString)
        {
            services.AddDbContextFactory<OrdersDbContext>(options => Configure(options, connectionString));
            services.AddDatabaseHealthCheck<OrdersDbContext>("orders-db");
            services.TryAddSingleton<ICustomerRepository, CustomerRepository>();
            services.TryAddSingleton<IOrderRepository, OrderRepository>();
        }

        services.TryAddSingleton<ICustomerRepository, InMemoryCustomerRepository>();
        services.TryAddSingleton<IOrderRepository, InMemoryOrderRepository>();

        // What other modules read orders through.
        services.TryAddSingleton<IOrderCatalog, OrderCatalog>();

        return services;
    }

    /// <summary>Applies this module's migrations on start (its schema). Nothing to do without a database.</summary>
    public static async Task PrepareOrdersDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        if (services.GetService<IDbContextFactory<OrdersDbContext>>() is not { } contexts)
            return;

        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await db.Database.MigrateAsync(cancellationToken);
    }

    /// <summary>
    /// Back to the sample customers and orders: everything else is removed and the samples are as they
    /// were written, whatever was changed on them. For a demo only. Nothing to do without a database.
    /// </summary>
    public static async Task ResetOrdersDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        if (services.GetService<IDbContextFactory<OrdersDbContext>>() is not { } contexts)
            return;

        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        // The lines go with their orders (cascade); the customers after, as orders point to them.
        await db.Orders.ExecuteDeleteAsync(cancellationToken);
        await db.Customers.ExecuteDeleteAsync(cancellationToken);
        db.Customers.AddRange(SampleOrders.BuildCustomers());
        db.Orders.AddRange(SampleOrders.BuildOrders());
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>Npgsql in snake_case, with the migration history inside the module's schema.</summary>
    internal static DbContextOptionsBuilder Configure(DbContextOptionsBuilder options, string connectionString) =>
        options
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, OrdersDbContext.Schema))
            .UseSnakeCaseNamingConvention();
}
