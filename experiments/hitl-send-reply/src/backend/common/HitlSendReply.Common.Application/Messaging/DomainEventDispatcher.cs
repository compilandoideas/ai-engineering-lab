using HitlSendReply.Common.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace HitlSendReply.Common.Application.Messaging;

/// <summary>
/// In process, in the caller's scope: a repository that saves an aggregate opens a scope, dispatches
/// in it, and the handlers share that scope's services (the transaction the aggregate is saved in).
/// </summary>
internal sealed class DomainEventDispatcher(IServiceProvider services) : IDomainEventDispatcher
{
    public async Task DispatchAsync(IHasDomainEvents source, CancellationToken cancellationToken = default)
    {
        var events = source.DomainEvents;
        source.ClearDomainEvents();

        foreach (var domainEvent in events)
        {
            var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(domainEvent.GetType());

            foreach (var handler in services.GetServices(handlerType).Cast<IDomainEventHandler>())
            {
                await handler.Handle(domainEvent, cancellationToken);
            }
        }
    }
}
