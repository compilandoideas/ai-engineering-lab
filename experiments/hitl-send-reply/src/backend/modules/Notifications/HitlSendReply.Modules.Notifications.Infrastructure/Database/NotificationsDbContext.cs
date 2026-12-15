using HitlSendReply.Modules.Notifications.Domain.Deliveries;
using Microsoft.EntityFrameworkCore;

namespace HitlSendReply.Modules.Notifications.Infrastructure.Database;

/// <summary>The Notifications module's tables, in its own schema of the shared "hitl" database.</summary>
public sealed class NotificationsDbContext(DbContextOptions<NotificationsDbContext> options) : DbContext(options)
{
    public const string Schema = "notifications";

    internal DbSet<Delivery> Deliveries => Set<Delivery>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(NotificationsDbContext).Assembly);
    }
}
