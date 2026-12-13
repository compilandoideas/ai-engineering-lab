namespace HitlSendReply.Common.Application.EventBus;

/// <summary>Reacts to another module's integration event. Lives in the consuming module's Presentation.</summary>
public interface IIntegrationEventHandler<in TIntegrationEvent> : IIntegrationEventHandler
    where TIntegrationEvent : IIntegrationEvent
{
    Task Handle(TIntegrationEvent integrationEvent, CancellationToken cancellationToken = default);
}

/// <summary>The same handler seen without its event type, so the bus can call any of them.</summary>
public interface IIntegrationEventHandler
{
    Task Handle(IIntegrationEvent integrationEvent, CancellationToken cancellationToken = default);
}
