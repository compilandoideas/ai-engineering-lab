using HitlSendReply.Modules.Notifications.Domain.Deliveries;

namespace HitlSendReply.Modules.Notifications.Domain.Abstractions.Repositories;

/// <summary>The deliveries. Saving one also dispatches its domain events, in the same transaction.</summary>
public interface IDeliveryRepository
{
    Task<Delivery?> FindAsync(DeliveryId deliveryId, CancellationToken cancellationToken = default);

    /// <summary>The delivery of one reply: a run, a ticket and the exact text.</summary>
    Task<Delivery?> FindByReplyAsync(string runId, string ticketId, string textHash, CancellationToken cancellationToken = default);

    /// <summary>Deliveries claimed before that moment and never decided: their attempt did not come back.</summary>
    Task<IReadOnlyList<Delivery>> ListClaimedBeforeAsync(DateTimeOffset moment, CancellationToken cancellationToken = default);

    Task AddAsync(Delivery delivery, CancellationToken cancellationToken = default);

    Task UpdateAsync(Delivery delivery, CancellationToken cancellationToken = default);
}
