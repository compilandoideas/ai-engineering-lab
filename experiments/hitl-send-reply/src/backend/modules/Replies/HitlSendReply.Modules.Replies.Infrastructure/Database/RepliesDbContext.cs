using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using Microsoft.EntityFrameworkCore;

namespace HitlSendReply.Modules.Replies.Infrastructure.Database;

/// <summary>
/// The Replies module's tables, in its own schema of the shared "hitl" database. Every store opens a
/// short context of its own (through a factory): the agent may call its tools in parallel, and a
/// context is not safe to share between them.
/// </summary>
public sealed class RepliesDbContext(DbContextOptions<RepliesDbContext> options) : DbContext(options)
{
    public const string Schema = "replies";

    internal DbSet<Run> Runs => Set<Run>();

    internal DbSet<Ticket> Tickets => Set<Ticket>();

    internal DbSet<SentReplyRow> SentReplies => Set<SentReplyRow>();

    internal DbSet<ApprovalRow> Approvals => Set<ApprovalRow>();

    internal DbSet<RejectionRow> Rejections => Set<RejectionRow>();

    internal DbSet<AuditEntryRow> AuditEntries => Set<AuditEntryRow>();

    internal DbSet<InboundEmailRow> InboundEmails => Set<InboundEmailRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RepliesDbContext).Assembly);
    }
}
