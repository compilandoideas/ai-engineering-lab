using HitlSendReply.Modules.Orders.Domain.Customers;
using HitlSendReply.Modules.Orders.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HitlSendReply.Modules.Orders.Infrastructure.Database.Configurations;

/// <summary>A customer in one row; the address is unique. Seeded with the sample customers.</summary>
internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customers");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Name).HasMaxLength(200);
        builder.Property(c => c.Address).HasMaxLength(320);
        builder.Property(c => c.Language).HasMaxLength(10);
        builder.Ignore(c => c.DomainEvents);
        // Postgres changes xmin on every write: a save that read an older one is refused.
        builder.Property(c => c.Version).IsRowVersion();

        builder.HasIndex(c => c.Address).IsUnique();

        builder.HasData(SampleOrders.Customers.Select(sample => new
        {
            Id = SampleOrders.CustomerIdOf(sample.Address),
            sample.Name,
            sample.Address,
            sample.Language,
            SampleOrders.CreatedAt,
        }));
    }
}
