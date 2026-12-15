using HitlSendReply.Common.Domain;

namespace HitlSendReply.Common.Application.Messaging;

/// <summary>Takes the events an aggregate raised, clears them and hands each to its handlers, in the current scope.</summary>
public interface IDomainEventDispatcher
{
    Task DispatchAsync(IHasDomainEvents source, CancellationToken cancellationToken = default);
}
