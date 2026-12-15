using HitlSendReply.Common.Application.EventBus;
using HitlSendReply.Modules.Notifications.IntegrationEvents;

namespace HitlSendReply.Modules.Notifications.IntegrationTests.Support;

/// <summary>What the Notifications module told the other modules, as Replies will hear it.</summary>
public sealed class DeliveryOutcomes
{
    private readonly List<IIntegrationEvent> _events = [];

    public void Add(IIntegrationEvent integrationEvent)
    {
        lock (_events)
        {
            _events.Add(integrationEvent);
        }
    }

    public IReadOnlyList<T> For<T>(Func<T, bool> match)
    {
        lock (_events)
        {
            return [.. _events.OfType<T>().Where(match)];
        }
    }
}

internal sealed class RecordEmailDelivered(DeliveryOutcomes outcomes) : IntegrationEventHandler<EmailDeliveredIntegrationEvent>
{
    public override Task Handle(EmailDeliveredIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        outcomes.Add(integrationEvent);
        return Task.CompletedTask;
    }
}

internal sealed class RecordEmailFailed(DeliveryOutcomes outcomes) : IntegrationEventHandler<EmailFailedIntegrationEvent>
{
    public override Task Handle(EmailFailedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        outcomes.Add(integrationEvent);
        return Task.CompletedTask;
    }
}
