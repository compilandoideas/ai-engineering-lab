using HitlSendReply.Modules.Notifications.Domain.Deliveries;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HitlSendReply.Modules.Notifications.Infrastructure.Database.Configurations;

/// <summary>The Delivery aggregate in one row. One delivery per reply: run, ticket and text hash are unique.</summary>
internal sealed class DeliveryConfiguration : IEntityTypeConfiguration<Delivery>
{
    public void Configure(EntityTypeBuilder<Delivery> builder)
    {
        builder.ToTable("deliveries");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).ValueGeneratedNever();
        builder.Property(d => d.RunId).HasMaxLength(64);
        builder.Property(d => d.TicketId).HasMaxLength(20);
        builder.Property(d => d.TextHash).HasMaxLength(64);
        builder.Property(d => d.Recipient).HasMaxLength(320);
        builder.Property(d => d.Subject).HasMaxLength(500);
        builder.Property(d => d.Language).HasMaxLength(10);
        builder.Property(d => d.Status).HasConversion<string>().HasMaxLength(20);
        builder.Ignore(d => d.DomainEvents);
        // Postgres changes xmin on every write: a save that read an older one is refused.
        builder.Property(d => d.Version).IsRowVersion();

        builder.HasIndex(d => new { d.RunId, d.TicketId, d.TextHash }).IsUnique();
    }
}
