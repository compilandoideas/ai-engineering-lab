namespace HitlSendReply.Common.Application.EventBus;

/// <summary>Publishes an integration event to every module that handles it.</summary>
public interface IEventBus
{
    Task PublishAsync<T>(T integrationEvent, CancellationToken cancellationToken = default)
        where T : IIntegrationEvent;
}
