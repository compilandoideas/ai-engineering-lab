using HitlSendReply.Common.Application.EventBus;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.IntegrationEvents;
using Microsoft.Extensions.Logging;

namespace HitlSendReply.Modules.Replies.Application.Publishing.SendReply;

/// <summary>
/// Logs each delivery and tells other modules about it (<see cref="ReplySentIntegrationEvent"/>).
/// Raised when a run starts (an auto-sent reply) or resumes (an approved or edited one), so it sits
/// with the run and not with one use case.
/// </summary>
internal sealed partial class ReplySentDomainEventHandler(IEventBus eventBus, ILogger<ReplySentDomainEventHandler> logger)
    : DomainEventHandler<ReplySentDomainEvent>
{
    public override async Task Handle(ReplySentDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        LogSent(domainEvent.RunId, domainEvent.TicketId, domainEvent.Channel, domainEvent.TextHash);

        await eventBus.PublishAsync(
            new ReplySentIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                domainEvent.RunId,
                domainEvent.TicketId,
                domainEvent.Recipient,
                domainEvent.Channel,
                domainEvent.TextHash),
            cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Run {RunId} sent a reply on ticket {TicketId} via {Channel} ({TextHash})")]
    private partial void LogSent(string runId, string ticketId, string channel, string textHash);
}
