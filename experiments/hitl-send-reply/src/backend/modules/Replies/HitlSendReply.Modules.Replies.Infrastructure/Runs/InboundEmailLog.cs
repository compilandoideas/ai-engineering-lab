using HitlSendReply.Contracts.Replies.InboundEmails;
using HitlSendReply.Modules.Replies.Application.Abstractions.Runs;
using HitlSendReply.Modules.Replies.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HitlSendReply.Modules.Replies.Infrastructure.Runs;

/// <summary>
/// What each email id produced, in Postgres. The email id is claimed with an insert before the run is
/// registered, so when the same email arrives twice at once only the first one registers a run.
/// </summary>
internal sealed class InboundEmailLog(IDbContextFactory<RepliesDbContext> contexts) : IInboundEmailLog
{
    public async Task<(InboundEmailResult Result, bool Duplicate)> GetOrRegisterAsync(
        string emailId,
        Func<Task<InboundEmailResult>> register,
        CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var claim = new InboundEmailRow { EmailId = emailId };
        db.InboundEmails.Add(claim);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return (await FirstAsync(emailId, cancellationToken), true);
        }

        InboundEmailResult result;

        try
        {
            result = await register();
        }
        catch
        {
            // Nothing was registered: free the id so a retry of the same email can register it.
            db.InboundEmails.Remove(claim);
            await db.SaveChangesAsync(CancellationToken.None);
            throw;
        }

        claim.Registered = true;
        claim.Status = result.Status.ToString();
        claim.RunId = result.RunId;
        claim.TicketId = result.TicketId;
        claim.Reason = result.Reason;
        await db.SaveChangesAsync(CancellationToken.None);
        return (result, false);
    }

    private async Task<InboundEmailResult> FirstAsync(string emailId, CancellationToken cancellationToken)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var row = await db.InboundEmails.AsNoTracking().SingleAsync(e => e.EmailId == emailId, cancellationToken);
        // The first delivery may still be registering its run: report it as started, with no run yet.
        return row.Registered
            ? new InboundEmailResult(Enum.Parse<InboundEmailStatus>(row.Status!), row.RunId, row.TicketId, row.Reason)
            : new InboundEmailResult(InboundEmailStatus.Started, null, null, "The first delivery of this email is still being registered.");
    }
}
