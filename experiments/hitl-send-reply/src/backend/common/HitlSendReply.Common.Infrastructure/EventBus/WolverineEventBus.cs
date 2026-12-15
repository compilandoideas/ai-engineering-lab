using HitlSendReply.Common.Application.EventBus;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;
using Wolverine.EntityFrameworkCore;

namespace HitlSendReply.Common.Infrastructure.EventBus;

/// <summary>
/// <see cref="IEventBus"/> on Wolverine. Inside a module's transaction (its repository enrolled its
/// DbContext in this scope's outbox) the event is stored with the module's changes and sent only
/// once they commit. Elsewhere, and without a database, it goes straight to Wolverine. Modules see
/// only <see cref="IEventBus"/>: changing the mechanism changes this class, not them.
/// </summary>
internal sealed class WolverineEventBus(IServiceProvider services) : IEventBus
{
    public async Task PublishAsync<T>(T integrationEvent, CancellationToken cancellationToken = default)
        where T : IIntegrationEvent
    {
        IMessageBus bus = services.GetService<IDbContextOutbox>() is { ActiveContext: not null } outbox
            ? outbox
            : services.GetRequiredService<IMessageBus>();
        await bus.PublishAsync(integrationEvent);
    }
}
