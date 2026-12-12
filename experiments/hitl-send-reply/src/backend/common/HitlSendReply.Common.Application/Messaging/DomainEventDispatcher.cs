using HitlSendReply.Common.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace HitlSendReply.Common.Application.Messaging;

/// <summary>
/// In process and after the change: the caller dispatches once the aggregate is updated. Each
/// dispatch gets its own scope, so it also works from a background task.
/// </summary>
internal sealed class DomainEventDispatcher(IServiceScopeFactory scopes) : IDomainEventDispatcher
{
    public async Task DispatchAsync(IHasDomainEvents source, CancellationToken cancellationToken = default)
    {
        var events = source.DomainEvents;
        source.ClearDomainEvents();
        if (events.Count == 0)
        {
            return;
        }

        using var scope = scopes.CreateScope();
        foreach (var domainEvent in events)
        {
            var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(domainEvent.GetType());
            foreach (var handler in scope.ServiceProvider.GetServices(handlerType).Cast<IDomainEventHandler>())
            {
                await handler.Handle(domainEvent, cancellationToken);
            }
        }
    }
}
