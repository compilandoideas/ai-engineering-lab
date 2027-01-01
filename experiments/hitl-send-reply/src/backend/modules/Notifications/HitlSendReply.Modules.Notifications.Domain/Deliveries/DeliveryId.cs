using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Notifications.Domain.Deliveries;

/// <summary>Which delivery. Not interchangeable with any other id.</summary>
public readonly record struct DeliveryId(Guid Value) : IEntityId
{
    public static DeliveryId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
