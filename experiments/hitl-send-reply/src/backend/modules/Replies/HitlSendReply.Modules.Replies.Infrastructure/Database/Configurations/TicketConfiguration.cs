using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HitlSendReply.Modules.Replies.Infrastructure.Database.Configurations;

/// <summary>
/// The tickets the system of record knows, with their order. The sample set is seeded by the
/// migration; English and Spanish tickets share ids, so the key is (language, id).
/// </summary>
internal sealed class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        builder.ToTable("tickets");
        builder.HasKey(t => new { t.Language, t.Id });
        builder.Property(t => t.Id).HasMaxLength(20);
        builder.Property(t => t.Language).HasConversion<string>().HasMaxLength(2);
        builder.Property(t => t.CustomerAddress).HasMaxLength(320);
        builder.Property(t => t.Channel).HasConversion<string>().HasMaxLength(20);
        builder.Ignore(t => t.DomainEvents);
        builder.HasIndex(t => t.CustomerAddress);

        builder.OwnsOne(t => t.Order, order =>
        {
            order.Property(o => o.Id).HasMaxLength(20).IsRequired();
            order.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
            order.Property(o => o.Currency).HasMaxLength(3);
            order.Property(o => o.Total).HasPrecision(12, 2);
            order.HasData(Seed().Select(t => new
            {
                TicketLanguage = t.Language,
                TicketId = t.Id,
                t.Order.Id,
                t.Order.Status,
                t.Order.ShippedOn,
                t.Order.EstimatedDelivery,
                t.Order.Total,
                t.Order.Currency,
            }));
        });

        // Every ticket has its order: the order columns live in the ticket row and are never empty.
        builder.Navigation(t => t.Order).IsRequired();

        builder.HasData(Seed().Select(t => new
        {
            t.Language,
            t.Id,
            t.CustomerAddress,
            t.Channel,
            t.IsClosed,
        }));
    }

    private static IEnumerable<Ticket> Seed() => SampleTickets.For(Language.En).Concat(SampleTickets.For(Language.Es));
}
