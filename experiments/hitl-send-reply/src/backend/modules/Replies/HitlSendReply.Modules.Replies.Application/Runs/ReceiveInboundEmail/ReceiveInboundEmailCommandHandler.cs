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
    public async Task<Result<InboundEmailResult>> Handle(ReceiveInboundEmailCommand email, CancellationToken cancellationToken)
    {
        var (result, duplicate) = await log.GetOrRegisterAsync(email.EmailId, () => RegisterAsync(email, cancellationToken), cancellationToken);
        return duplicate ? result with { Status = InboundEmailStatus.Duplicate } : result;
    }

    private async Task<InboundEmailResult> RegisterAsync(ReceiveInboundEmailCommand email, CancellationToken cancellationToken)
    {
        if (await matcher.MatchAsync(email.From, email.Subject, cancellationToken) is not { } ticket)
        {
            return new InboundEmailResult(InboundEmailStatus.Unmatched, null, null, "No ticket for this sender or subject.");
        }

        var session = sessions.Create(ticket);
        var run = Run.Start(session.RunId, ticket.Id, email.Body, session.Mode, session.Scenario);
        var running = new ActiveRun(session);
        await runs.AddAsync(run, cancellationToken);
        active.Add(run.Id, running);
        running.StartInBackground(
            run,
            () => session.Agent.StartAsync(ticket.Id, email.Body, CancellationToken.None),
            ex => LogStartFailed(run.Id, ticket.Id, ex),
            async started =>
            {
                await runs.UpdateAsync(started);
                await events.DispatchAsync(started);
            });
        return new InboundEmailResult(InboundEmailStatus.Started, run.Id, ticket.Id, null);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Run {RunId} for ticket {TicketId} failed to start")]
    private partial void LogStartFailed(string runId, string ticketId, Exception exception);
}
