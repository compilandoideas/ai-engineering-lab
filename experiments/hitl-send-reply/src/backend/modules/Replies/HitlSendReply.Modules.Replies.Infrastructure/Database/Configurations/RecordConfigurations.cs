using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HitlSendReply.Modules.Replies.Infrastructure.Database.Configurations;

internal sealed class SentReplyRowConfiguration : IEntityTypeConfiguration<SentReplyRow>
{
    public void Configure(EntityTypeBuilder<SentReplyRow> builder)
    {
        builder.ToTable("sent_replies");
        // Sending is idempotent: one row per run, ticket and exact text.
        builder.HasKey(s => new { s.RunId, s.TicketId, s.TextHash });
        builder.Property(s => s.RunId).HasMaxLength(64);
        builder.Property(s => s.TicketId).HasMaxLength(20);
        builder.Property(s => s.TextHash).HasMaxLength(64);
        builder.Property(s => s.Recipient).HasMaxLength(320);
        builder.Property(s => s.Channel).HasMaxLength(20);
    }
}

internal sealed class ApprovalRowConfiguration : IEntityTypeConfiguration<ApprovalRow>
{
    public void Configure(EntityTypeBuilder<ApprovalRow> builder)
    {
        builder.ToTable("approvals");
        builder.HasKey(a => new { a.RunId, a.TicketId, a.TextHash });
        builder.Property(a => a.RunId).HasMaxLength(64);
        builder.Property(a => a.TicketId).HasMaxLength(20);
        builder.Property(a => a.TextHash).HasMaxLength(64);
        builder.Property(a => a.AuthorizedBy).HasMaxLength(200);
    }
}

internal sealed class RejectionRowConfiguration : IEntityTypeConfiguration<RejectionRow>
{
    public void Configure(EntityTypeBuilder<RejectionRow> builder)
    {
        builder.ToTable("rejections");
        builder.HasKey(r => new { r.RunId, r.TicketId, r.TextHash });
        builder.Property(r => r.RunId).HasMaxLength(64);
        builder.Property(r => r.TicketId).HasMaxLength(20);
        builder.Property(r => r.TextHash).HasMaxLength(64);
    }
}

internal sealed class AuditEntryRowConfiguration : IEntityTypeConfiguration<AuditEntryRow>
{
    public void Configure(EntityTypeBuilder<AuditEntryRow> builder)
    {
        builder.ToTable("audit_entries");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).UseIdentityAlwaysColumn();
        builder.Property(a => a.RunId).HasMaxLength(64);
        builder.Property(a => a.Event).HasMaxLength(40);
        builder.Property(a => a.CallId).HasMaxLength(128);
        builder.Property(a => a.TicketId).HasMaxLength(20);
        builder.Property(a => a.TextHash).HasMaxLength(64);
        builder.Property(a => a.Recipient).HasMaxLength(320);
        builder.Property(a => a.Channel).HasMaxLength(20);
        builder.Property(a => a.Outcome).HasMaxLength(20);
        builder.Property(a => a.Stage).HasMaxLength(20);
        builder.Property(a => a.Actor).HasMaxLength(200);
        builder.HasIndex(a => a.RunId);
    }
}

internal sealed class InboundEmailRowConfiguration : IEntityTypeConfiguration<InboundEmailRow>
{
    public void Configure(EntityTypeBuilder<InboundEmailRow> builder)
    {
        builder.ToTable("inbound_emails");
        builder.HasKey(e => e.EmailId);
        builder.Property(e => e.EmailId).HasMaxLength(200);
        builder.Property(e => e.Status).HasMaxLength(20);
        builder.Property(e => e.RunId).HasMaxLength(64);
        builder.Property(e => e.TicketId).HasMaxLength(20);
    }
}
