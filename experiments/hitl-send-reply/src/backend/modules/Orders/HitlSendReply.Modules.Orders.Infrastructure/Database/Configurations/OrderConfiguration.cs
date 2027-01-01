using HitlSendReply.Modules.Orders.Domain.Customers;
using HitlSendReply.Modules.Orders.Domain.Orders;
using HitlSendReply.Modules.Orders.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HitlSendReply.Modules.Orders.Infrastructure.Database.Configurations;

/// <summary>
/// An order and its lines (their own table, loaded with the order). The number is unique within a
/// customer. The total is not stored: it is the sum of the lines. Seeded with the sample orders.
/// </summary>
internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    private const string LineOrderId = "OrderId";

    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();
        builder.Property(o => o.Number).HasMaxLength(20);
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(o => o.Currency).HasMaxLength(3);
        builder.Ignore(o => o.Total);
        builder.Ignore(o => o.DomainEvents);
        // Postgres changes xmin on every write: a save that read an older one is refused.
        builder.Property(o => o.Version).IsRowVersion();

        builder.HasOne<Customer>().WithMany().HasForeignKey(o => o.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(o => new { o.CustomerId, o.Number }).IsUnique();

        builder.OwnsMany(o => o.Lines, line =>
        {
            line.ToTable("order_lines");
            line.WithOwner().HasForeignKey(LineOrderId);
            line.HasKey(l => l.Id);
            line.Property(l => l.Id).ValueGeneratedNever();
            line.Property(l => l.Name).HasMaxLength(200);
            line.Property(l => l.UnitPrice).HasPrecision(12, 2);
            line.Ignore(l => l.Subtotal);

            line.HasData(SampleOrders.Orders.SelectMany(order => order.Lines.Select((sample, position) => new
            {
                Id = SampleOrders.LineId(order.CustomerAddress, order.Number, position),
                OrderId = SampleOrders.OrderIdOf(order.CustomerAddress, order.Number),
                sample.Name,
                sample.Quantity,
                sample.UnitPrice,
                Position = position,
            })));
        });
        builder.Navigation(o => o.Lines).HasField("_lines").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasData(SampleOrders.Orders.Select(sample => new
        {
            Id = SampleOrders.OrderIdOf(sample.CustomerAddress, sample.Number),
            CustomerId = SampleOrders.CustomerIdOf(sample.CustomerAddress),
            sample.Number,
            sample.Status,
            sample.ShippedOn,
            sample.EstimatedDelivery,
            Currency = Order.DefaultCurrency,
            SampleOrders.CreatedAt,
        }));
    }
}
