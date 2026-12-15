using HitlSendReply.Modules.Replies.Application.Services;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Contracts.Replies.InboundEmails;
using HitlSendReply.Modules.Replies.Application.Abstractions.Runs;
using HitlSendReply.Modules.Replies.Application.Abstractions.Sessions;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Services;
using Microsoft.Extensions.Logging;

namespace HitlSendReply.Modules.Replies.Application.Runs.ReceiveInboundEmail;

/// <summary>
/// An inbound email becomes a run on its ticket. Sent by the webhook today; a queue consumer
/// would send the same command. It answers as soon as the run is registered: the agent drafts in
/// the background, so the sender never waits for the model. Idempotent by EmailId.
/// </summary>
internal sealed partial class ReceiveInboundEmailCommandHandler(
    IInboundEmailLog log,
    IRunRepository runs,
    IActiveRuns active,
    IRunSessionFactory sessions,
    ITicketMatcher matcher,
    IDomainEventDispatcher events,
    ILogger<ReceiveInboundEmailCommandHandler> logger)
    : ICommandHandler<ReceiveInboundEmailCommand, InboundEmailResult>
{
    public Task<Result<InboundEmailResult>> Handle(ReceiveInboundEmailCommand email, CancellationToken cancellationToken)
    {
        var result = log.GetOrRegister(email.EmailId, () => Register(email), out var duplicate);
        return Task.FromResult(Result.Success(duplicate ? result with { Status = InboundEmailStatus.Duplicate } : result));
    }

    private InboundEmailResult Register(ReceiveInboundEmailCommand email)
    {
        if (matcher.Match(email.From, email.Subject) is not { } ticket)
        {
            return new InboundEmailResult(InboundEmailStatus.Unmatched, null, null, "No ticket for this sender or subject.");
        }

        var session = sessions.Create(ticket);
        var run = Run.Start(Guid.NewGuid().ToString("n"), ticket.Id, email.Body);
        var running = new ActiveRun(session);
        runs.Add(run);
        active.Add(run.Id, running);
        running.StartInBackground(
            run,
            () => session.Agent.StartAsync(ticket.Id, email.Body, CancellationToken.None),
            ex => LogStartFailed(run.Id, ticket.Id, ex),
            started => events.DispatchAsync(started));
        return new InboundEmailResult(InboundEmailStatus.Started, run.Id, ticket.Id, null);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Run {RunId} for ticket {TicketId} failed to start")]
    private partial void LogStartFailed(string runId, string ticketId, Exception exception);
}
