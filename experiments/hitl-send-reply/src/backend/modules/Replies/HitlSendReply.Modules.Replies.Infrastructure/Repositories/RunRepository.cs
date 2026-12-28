using HitlSendReply.Common.Application.Exceptions;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Wolverine.EntityFrameworkCore;

namespace HitlSendReply.Modules.Replies.Infrastructure.Repositories;

/// <summary>
/// Runs in Postgres. Each save opens a scope with its own context enrolled in Wolverine's outbox,
/// dispatches the run's events in that scope and commits once: the run and the integration events
/// its handlers publish (ReplySent for Notifications) are stored together, or neither is.
/// </summary>
internal sealed class RunRepository(IDbContextFactory<RepliesDbContext> contexts, IServiceScopeFactory scopes) : IRunRepository
{
    public async Task<Run?> FindAsync(RunId runId, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await db.Runs.AsNoTracking().SingleOrDefaultAsync(r => r.Id == runId, cancellationToken);
    }

    public async Task<IReadOnlyList<Run>> ListForTicketAsync(TicketId ticketId, Language language, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await db.Runs.AsNoTracking().Where(r => r.TicketId == ticketId && r.Language == language).ToListAsync(cancellationToken);
    }

    public Task AddAsync(Run run, CancellationToken cancellationToken = default) =>
        SaveAsync(run, db => db.Runs.Add(run), cancellationToken);

    public Task UpdateAsync(Run run, CancellationToken cancellationToken = default) =>
        SaveAsync(run, db => db.Runs.Update(run), cancellationToken);

    private async Task SaveAsync(Run run, Action<RepliesDbContext> change, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var outbox = scope.ServiceProvider.GetRequiredService<IDbContextOutbox>();
        outbox.Enroll(db);

        change(db);
        await scope.ServiceProvider.GetRequiredService<IDomainEventDispatcher>().DispatchAsync(run, cancellationToken);

        try
        {
            await outbox.SaveChangesAndFlushMessagesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException stale)
        {
            throw new ConcurrencyConflictException($"Run {run.Id}", stale);
        }
    }
}
