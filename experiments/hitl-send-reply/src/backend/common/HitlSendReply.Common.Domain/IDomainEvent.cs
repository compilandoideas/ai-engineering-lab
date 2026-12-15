namespace HitlSendReply.Common.Domain;

/// <summary>Something that happened in the domain, as the aggregate that raised it saw it.</summary>
public interface IDomainEvent
{
    Guid Id { get; }

    DateTime OccurredOnUtc { get; }
}
