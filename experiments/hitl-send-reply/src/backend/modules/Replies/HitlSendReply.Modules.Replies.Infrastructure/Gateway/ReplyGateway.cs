using HitlSendReply.Modules.Replies.Domain.Abstractions.Gateway;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HitlSendReply.Modules.Replies.Infrastructure.Gateway;

/// <summary>
/// The replies a run delivered, in Postgres. The table's key (run, ticket, text hash) makes sending
/// idempotent even when two calls race: the second insert fails and nothing is sent twice. Delivery
/// to the customer itself comes with the Notifications module.
/// </summary>
internal sealed class ReplyGateway(IDbContextFactory<RepliesDbContext> contexts, string runId, TimeProvider clock) : IReplyGateway
{
    public async Task<IReadOnlyList<SentReply>> SentAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var rows = await db.SentReplies.AsNoTracking()
            .Where(s => s.RunId == runId)
            .OrderBy(s => s.SentAt)
            .ToListAsync(cancellationToken);
        return rows
            .Select(s => SentReply.Create(ReplyKey.For(new TicketId(s.TicketId), s.Text), s.Recipient, Enum.Parse<Channel>(s.Channel), s.Text, s.SentAt))
            .ToList();
    }

    public async Task<bool> HasSentAsync(ReplyKey key, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await db.SentReplies.AnyAsync(
            s => s.RunId == runId && s.TicketId == key.TicketId.Value && s.TextHash == key.TextHash, cancellationToken);
    }

    public async Task<bool> TrySendAsync(ReplyKey key, string recipient, Channel channel, string text, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        db.SentReplies.Add(new SentReplyRow
        {
            RunId = runId,
            TicketId = key.TicketId.Value,
            TextHash = key.TextHash,
            Recipient = recipient,
            Channel = channel.ToString(),
            Text = text,
            SentAt = clock.GetUtcNow(),
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
    }
}
