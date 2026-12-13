namespace HitlSendReply.Common.Application.EventBus;

/// <summary>
/// A fact one module publishes for other modules. Unlike a domain event, it is part of the module's
/// public surface: it lives in the module's IntegrationEvents project and carries only plain data.
/// </summary>
public interface IIntegrationEvent
{
    Guid Id { get; }

    DateTime OccurredOnUtc { get; }
}
