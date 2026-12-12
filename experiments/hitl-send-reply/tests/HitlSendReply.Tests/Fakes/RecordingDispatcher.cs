using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;

namespace HitlSendReply.Tests.Fakes;

/// <summary>Keeps the events instead of handing them to handlers.</summary>
public sealed class RecordingDispatcher : IDomainEventDispatcher
{
    private readonly List<IDomainEvent> _events = [];

    public IReadOnlyList<IDomainEvent> Events
    {
        get
        {
            lock (_events)
            {
                return [.. _events];
            }
        }
    }

    public Task DispatchAsync(IHasDomainEvents source, CancellationToken cancellationToken = default)
    {
        lock (_events)
        {
            _events.AddRange(source.DomainEvents);
        }

        source.ClearDomainEvents();
        return Task.CompletedTask;
    }
}
