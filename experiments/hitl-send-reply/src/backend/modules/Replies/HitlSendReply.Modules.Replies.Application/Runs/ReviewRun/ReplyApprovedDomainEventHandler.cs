using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Replies.Domain.Runs;
using Microsoft.Extensions.Logging;

namespace HitlSendReply.Modules.Replies.Application.Runs.ReviewRun;

/// <summary>Logs who approved a reply, and whether they approved their own version.</summary>
internal sealed partial class ReplyApprovedDomainEventHandler(ILogger<ReplyApprovedDomainEventHandler> logger)
    : DomainEventHandler<ReplyApprovedDomainEvent>
{
    public override Task Handle(ReplyApprovedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        LogApproved(domainEvent.RunId, domainEvent.CallId, domainEvent.Reviewer, domainEvent.Edited);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Run {RunId}: review {CallId} approved by {Reviewer} (edited: {Edited})")]
    private partial void LogApproved(string runId, string callId, string reviewer, bool edited);
}
