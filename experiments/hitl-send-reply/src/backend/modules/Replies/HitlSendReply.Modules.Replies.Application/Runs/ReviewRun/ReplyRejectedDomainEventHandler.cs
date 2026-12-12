using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Replies.Domain.Runs;
using Microsoft.Extensions.Logging;

namespace HitlSendReply.Modules.Replies.Application.Runs.ReviewRun;

/// <summary>Logs who rejected a reply and why.</summary>
internal sealed partial class ReplyRejectedDomainEventHandler(ILogger<ReplyRejectedDomainEventHandler> logger)
    : DomainEventHandler<ReplyRejectedDomainEvent>
{
    public override Task Handle(ReplyRejectedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        LogRejected(domainEvent.RunId, domainEvent.CallId, domainEvent.Reviewer, domainEvent.Reason);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Run {RunId}: review {CallId} rejected by {Reviewer}: {Reason}")]
    private partial void LogRejected(string runId, string callId, string reviewer, string reason);
}
