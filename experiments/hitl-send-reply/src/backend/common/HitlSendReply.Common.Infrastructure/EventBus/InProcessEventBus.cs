using HitlSendReply.Common.Application.EventBus;
using Microsoft.Extensions.DependencyInjection;

namespace HitlSendReply.Common.Infrastructure.EventBus;

/// <summary>
/// Hands each integration event to its handlers in this process, in a scope of their own. Enough
/// while every module runs in one process with no database; with one, the publisher would write to
/// an outbox in the same transaction and a job would deliver it, so an event is never lost.
/// </summary>
internal sealed class InProcessEventBus(IServiceScopeFactory scopes) : IEventBus
{
    public async Task PublishAsync<T>(T integrationEvent, CancellationToken cancellationToken = default)
        where T : IIntegrationEvent
    {
        using var scope = scopes.CreateScope();
        var handlerType = typeof(IIntegrationEventHandler<>).MakeGenericType(integrationEvent.GetType());
        foreach (var handler in scope.ServiceProvider.GetServices(handlerType).Cast<IIntegrationEventHandler>())
        {
            await handler.Handle(integrationEvent, cancellationToken);
        }
    }
}
