using Microsoft.EntityFrameworkCore;

namespace HitlSendReply.Inbox.Mailbox;

public sealed class MailboxDbContext(DbContextOptions<MailboxDbContext> options) : DbContext(options)
{
    /// <summary>The mailbox tables, in the Inbox service's own database "inbox": no part of the product shares it.</summary>
    public const string Schema = "mailbox";

    public const int AddressLength = 320;
    public const int SubjectLength = 500;
    public const int MessageIdLength = 998;

    public DbSet<InboundEmail> Emails => Set<InboundEmail>();
    public DbSet<EmailReply> Replies => Set<EmailReply>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        var email = modelBuilder.Entity<InboundEmail>();
        email.ToTable("inbound_emails");
        email.HasKey(e => e.Id);
        email.Property(e => e.From).HasMaxLength(AddressLength);
        email.Property(e => e.To).HasMaxLength(AddressLength);
        email.Property(e => e.Subject).HasMaxLength(SubjectLength);
        email.Property(e => e.Status).HasConversion<string>().HasMaxLength(20);
        email.Property(e => e.TicketId).HasMaxLength(20);
        email.Property(e => e.RunId).HasMaxLength(64);
        email.HasIndex(e => e.ReceivedAt);
        // The Idempotent Receiver: a sender's Message-ID is saved once, whatever the poller reads again.
        // The sender chooses the Message-ID, so it is unique per sender, not on its own.
        email.Property(e => e.MessageId).HasMaxLength(MessageIdLength);
        email.HasIndex(e => new { e.From, e.MessageId }).IsUnique();

        var reply = modelBuilder.Entity<EmailReply>();
        reply.ToTable("email_replies");
        reply.HasKey(r => r.Id);
        reply.HasOne<InboundEmail>().WithMany().HasForeignKey(r => r.EmailId);
        reply.Property(r => r.RunId).HasMaxLength(64);
        reply.Property(r => r.CallId).HasMaxLength(128);
        reply.Property(r => r.Recipient).HasMaxLength(320);
        reply.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
        reply.Property(r => r.Reviewer).HasMaxLength(200);
        // A review is stored once, however many times the run is read back.
        reply.HasIndex(r => new { r.EmailId, r.CallId }).IsUnique();
    }
}
