using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Replies.Domain.Runs;
using Microsoft.Extensions.Logging;

namespace HitlSendReply.Modules.Replies.Application.Runs;

/// <summary>
/// Logs each delivery. Raised when a run starts (an auto-sent reply) or resumes (an approved or
/// edited one), so it sits with the run and not with one use case. A notification would hook in here.
/// </summary>
internal sealed partial class ReplySentDomainEventHandler(ILogger<ReplySentDomainEventHandler> logger)
    : DomainEventHandler<ReplySentDomainEvent>
{
    public override Task Handle(ReplySentDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        LogSent(domainEvent.RunId, domainEvent.TicketId, domainEvent.Channel, domainEvent.TextHash);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Run {RunId} sent a reply on ticket {TicketId} via {Channel} ({TextHash})")]
    private partial void LogSent(string runId, string ticketId, string channel, string textHash);
}
