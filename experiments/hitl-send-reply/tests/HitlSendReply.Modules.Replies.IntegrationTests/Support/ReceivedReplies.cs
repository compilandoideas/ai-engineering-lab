using HitlSendReply.Common.Application.EventBus;
using HitlSendReply.Modules.Replies.IntegrationEvents;

namespace HitlSendReply.Modules.Replies.IntegrationTests.Support;

/// <summary>What <see cref="RecordReplySent"/> received, the way another module would.</summary>
public sealed class ReceivedReplies
{
    private readonly List<ReplySentIntegrationEvent> _events = [];

    public IReadOnlyList<ReplySentIntegrationEvent> Events
    {
        get
        {
            lock (_events)
            {
                return [.. _events];
            }
        }
    }

    public void Add(ReplySentIntegrationEvent integrationEvent)
    {
        lock (_events)
        {
            _events.Add(integrationEvent);
        }
    }

    /// <summary>Waits until the run's event arrives; null if it does not within the timeout.</summary>
    public async Task<ReplySentIntegrationEvent?> WaitForAsync(string runId, TimeSpan? timeout = null)
    {
        var until = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(15));
        while (DateTime.UtcNow < until)
        {
            if (Events.FirstOrDefault(e => e.RunId == runId) is { } received)
            {
                return received;
            }

            await Task.Delay(50);
        }

        return null;
    }
}

/// <summary>A handler in another assembly, as another module's Presentation would have.</summary>
internal sealed class RecordReplySent(ReceivedReplies received) : IntegrationEventHandler<ReplySentIntegrationEvent>
{
    public override Task Handle(ReplySentIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        received.Add(integrationEvent);
        return Task.CompletedTask;
    }
}
