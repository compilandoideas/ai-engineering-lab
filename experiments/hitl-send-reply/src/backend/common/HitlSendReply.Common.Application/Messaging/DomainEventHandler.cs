using HitlSendReply.Common.Domain;

namespace HitlSendReply.Common.Application.Messaging;

/// <summary>Base for a domain event handler: implement the typed Handle, the untyped one is done here.</summary>
public abstract class DomainEventHandler<TDomainEvent> : IDomainEventHandler<TDomainEvent>
    where TDomainEvent : IDomainEvent
{
    public abstract Task Handle(TDomainEvent domainEvent, CancellationToken cancellationToken = default);

    public Task Handle(IDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        Handle((TDomainEvent)domainEvent, cancellationToken);
}
