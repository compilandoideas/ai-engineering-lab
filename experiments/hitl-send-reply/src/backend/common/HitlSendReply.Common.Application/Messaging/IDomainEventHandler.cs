using HitlSendReply.Common.Domain;

namespace HitlSendReply.Common.Application.Messaging;

/// <summary>Reacts to one kind of domain event. Registered by assembly scan, like the command handlers.</summary>
public interface IDomainEventHandler<in TDomainEvent> : IDomainEventHandler
    where TDomainEvent : IDomainEvent
{
    Task Handle(TDomainEvent domainEvent, CancellationToken cancellationToken = default);
}

/// <summary>The same handler seen without its event type, so the dispatcher can call any of them.</summary>
public interface IDomainEventHandler
{
    Task Handle(IDomainEvent domainEvent, CancellationToken cancellationToken = default);
}
