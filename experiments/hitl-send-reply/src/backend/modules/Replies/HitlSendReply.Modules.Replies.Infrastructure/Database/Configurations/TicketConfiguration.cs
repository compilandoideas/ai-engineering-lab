using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HitlSendReply.Modules.Replies.Infrastructure.Database.Configurations;

/// <summary>
/// The tickets: who the customer is, on which channel and in which language. Their orders are not
/// here; they are read from the order catalog when a ticket is loaded. The sample set is seeded by
/// the migration; English and Spanish sample tickets share ids, so the key is (language, id).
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
        // Postgres changes xmin on every write: a save that read an older one is refused.
        builder.Property(t => t.Version).IsRowVersion();
        builder.Ignore(t => t.Orders);
        builder.Ignore(t => t.CustomerName);
        builder.HasIndex(t => t.CustomerAddress);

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
