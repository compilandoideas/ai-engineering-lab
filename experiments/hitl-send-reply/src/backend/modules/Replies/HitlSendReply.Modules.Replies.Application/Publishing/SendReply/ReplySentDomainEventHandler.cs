using HitlSendReply.Common.Application.EventBus;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.IntegrationEvents;
using Microsoft.Extensions.Logging;

namespace HitlSendReply.Modules.Replies.Application.Publishing.SendReply;

/// <summary>
/// Turns a reply sent by SendReply into <see cref="ReplySentIntegrationEvent"/>, the public fact other
/// modules listen to (Notifications will deliver it), and logs it. The run raises the domain event
/// whether the policy sent the reply on its own or a person approved it.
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
