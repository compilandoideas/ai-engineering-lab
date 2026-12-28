using HitlSendReply.Common.Application.EventBus;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Orders.Domain.Customers;
using HitlSendReply.Modules.Orders.IntegrationEvents;

namespace HitlSendReply.Modules.Orders.Application.Customers.CreateCustomer;

/// <summary>
/// Tells the other modules there is a new customer (Replies opens their ticket). Runs while the
/// customer is saved, so the integration event is stored with it (outbox) or not at all.
/// </summary>
internal sealed class CustomerCreatedDomainEventHandler(IEventBus eventBus) : DomainEventHandler<CustomerCreatedDomainEvent>
{
    public override Task Handle(CustomerCreatedDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        eventBus.PublishAsync(
            new CustomerCreatedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                domainEvent.CustomerId.Value,
                domainEvent.Name,
                domainEvent.Address,
                domainEvent.Language),
            cancellationToken);
}
