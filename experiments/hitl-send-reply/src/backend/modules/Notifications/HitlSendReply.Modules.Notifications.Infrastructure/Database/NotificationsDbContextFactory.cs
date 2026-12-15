using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace HitlSendReply.Modules.Notifications.Infrastructure.Database;

/// <summary>
/// For "dotnet ef" only: builds the context without a host. Migrations are generated, not run, from
/// here, so the connection string is a placeholder; the API applies them against the real database.
/// </summary>
internal sealed class NotificationsDbContextFactory : IDesignTimeDbContextFactory<NotificationsDbContext>
{
    public NotificationsDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<NotificationsDbContext>();
        DependencyInjection.Configure(options, "Host=localhost;Database=hitl");
        return new NotificationsDbContext(options.Options);
    }
}
