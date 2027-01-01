using HitlSendReply.Common.Application.Exceptions;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Notifications.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Notifications.Domain.Deliveries;
using HitlSendReply.Modules.Notifications.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Wolverine.EntityFrameworkCore;

namespace HitlSendReply.Modules.Notifications.Infrastructure.Repositories;

/// <summary>
/// Deliveries in Postgres. Each save opens a scope with its own context enrolled in Wolverine's
/// outbox, dispatches the delivery's events in that scope and commits once: the delivery's state and
/// the integration events it publishes (EmailDelivered, EmailFailed) are stored together.
/// </summary>
internal sealed class DeliveryRepository(IDbContextFactory<NotificationsDbContext> contexts, IServiceScopeFactory scopes)
    : IDeliveryRepository
{
    public async Task<Delivery?> FindAsync(DeliveryId deliveryId, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await db.Deliveries.AsNoTracking().SingleOrDefaultAsync(d => d.Id == deliveryId, cancellationToken);
    }

    public async Task<Delivery?> FindByReplyAsync(string runId, string ticketId, string textHash, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await db.Deliveries.AsNoTracking()
            .SingleOrDefaultAsync(d => d.RunId == runId && d.TicketId == ticketId && d.TextHash == textHash, cancellationToken);
    }

    public async Task<IReadOnlyList<Delivery>> ListClaimedBeforeAsync(DateTimeOffset moment, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await db.Deliveries.AsNoTracking()
            .Where(d => d.Status == DeliveryStatus.Sending && d.ClaimedAt != null && d.ClaimedAt <= moment)
            .ToListAsync(cancellationToken);
    }

    public Task AddAsync(Delivery delivery, CancellationToken cancellationToken = default) =>
        SaveAsync(delivery, db => db.Deliveries.Add(delivery), cancellationToken);

    public Task UpdateAsync(Delivery delivery, CancellationToken cancellationToken = default) =>
        SaveAsync(delivery, db => db.Deliveries.Update(delivery), cancellationToken);

    private async Task SaveAsync(Delivery delivery, Action<NotificationsDbContext> change, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var outbox = scope.ServiceProvider.GetRequiredService<IDbContextOutbox>();
        outbox.Enroll(db);

        change(db);
        await scope.ServiceProvider.GetRequiredService<IDomainEventDispatcher>().DispatchAsync(delivery, cancellationToken);

        try
        {
            await outbox.SaveChangesAndFlushMessagesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException stale)
        {
            throw new ConcurrencyConflictException($"Delivery {delivery.Id}", stale);
        }
    }
}
