using HitlSendReply.Common.Application.EventBus;

namespace HitlSendReply.Modules.Orders.IntegrationEvents;

/// <summary>A customer was created: who they are, where they are answered and in which language ("en", "es").</summary>
public sealed class CustomerCreatedIntegrationEvent : IntegrationEvent
{
    public CustomerCreatedIntegrationEvent(
        Guid id,
        DateTime occurredOnUtc,
        Guid customerId,
        string name,
        string address,
        string language)
        : base(id, occurredOnUtc)
    {
        CustomerId = customerId;
        Name = name;
        Address = address;
        Language = language;
    }

    public Guid CustomerId { get; init; }

    public string Name { get; init; }

    public string Address { get; init; }

    public string Language { get; init; }
}
