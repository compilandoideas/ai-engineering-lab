using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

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

    // The typed ids are stored as the text they wrap.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<RunId>().HaveConversion<RunIdConverter>();
        configurationBuilder.Properties<TicketId>().HaveConversion<TicketIdConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RepliesDbContext).Assembly);
    }

    private sealed class RunIdConverter() : ValueConverter<RunId, string>(id => id.Value, value => new RunId(value));

    private sealed class TicketIdConverter() : ValueConverter<TicketId, string>(id => id.Value, value => new TicketId(value));
}
