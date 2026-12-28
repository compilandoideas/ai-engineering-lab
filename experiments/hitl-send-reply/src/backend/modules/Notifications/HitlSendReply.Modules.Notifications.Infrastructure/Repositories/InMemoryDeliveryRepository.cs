using System.Collections.Concurrent;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Notifications.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Notifications.Domain.Deliveries;
using Microsoft.Extensions.DependencyInjection;

namespace HitlSendReply.Modules.Notifications.Infrastructure.Repositories;

/// <summary>
/// Deliveries for as long as the process lives (no database: tests, a run without Aspire). A save
/// dispatches the events the delivery raised, in a scope of their own; built without a container
/// (unit tests), the events stay on the delivery.
/// </summary>
public sealed class InMemoryDeliveryRepository(IServiceScopeFactory? scopes = null) : IDeliveryRepository
{
    private readonly ConcurrentDictionary<DeliveryId, Delivery> _deliveries = new();

    public Task<Delivery?> FindAsync(DeliveryId deliveryId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_deliveries.GetValueOrDefault(deliveryId));

    public Task<Delivery?> FindByReplyAsync(string runId, string ticketId, string textHash, CancellationToken cancellationToken = default) =>
        Task.FromResult(_deliveries.Values.FirstOrDefault(d => d.RunId == runId && d.TicketId == ticketId && d.TextHash == textHash));

    public Task<IReadOnlyList<Delivery>> ListClaimedBeforeAsync(DateTimeOffset moment, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Delivery>>(
            [.. _deliveries.Values.Where(d => d.Status == DeliveryStatus.Sending && d.ClaimedAt is { } claimed && claimed <= moment)]);

    public Task AddAsync(Delivery delivery, CancellationToken cancellationToken = default)
    {
        _deliveries[delivery.Id] = delivery;
        return DispatchAsync(delivery, cancellationToken);
    }

    public Task UpdateAsync(Delivery delivery, CancellationToken cancellationToken = default) => DispatchAsync(delivery, cancellationToken);

    private async Task DispatchAsync(Delivery delivery, CancellationToken cancellationToken)
    {
        if (scopes is null)
            return;

        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IDomainEventDispatcher>().DispatchAsync(delivery, cancellationToken);
    }
}
