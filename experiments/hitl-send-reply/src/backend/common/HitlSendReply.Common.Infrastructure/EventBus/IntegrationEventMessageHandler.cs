using HitlSendReply.Common.Application.EventBus;
using Microsoft.Extensions.DependencyInjection;

namespace HitlSendReply.Common.Infrastructure.EventBus;

/// <summary>
/// The only handler Wolverine knows, one closed type per integration event that some module handles.
/// It hands the event to the modules' <see cref="IIntegrationEventHandler{TIntegrationEvent}"/>, in a
/// scope of their own, so their handlers (in each module's Presentation) never reference Wolverine.
/// Public because Wolverine generates code that calls it.
/// </summary>
public sealed class IntegrationEventMessageHandler<TIntegrationEvent>(IServiceScopeFactory scopes)
    where TIntegrationEvent : IIntegrationEvent
{
    public async Task Handle(TIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();

        foreach (var handler in scope.ServiceProvider.GetServices<IIntegrationEventHandler<TIntegrationEvent>>())
        {
            await handler.Handle(integrationEvent, cancellationToken);
        }
    }
}
