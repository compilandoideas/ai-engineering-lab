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
            return new InboundEmailResult(InboundEmailStatus.Unmatched, null, null, "No ticket for this sender or subject.");

        var session = sessions.Create(ticket);
        var message = Fit(email.Body);
        // A ticket matched by the id in the subject can come from any address: its text is answered, never quoted.
        var senderIsCustomer = string.Equals(email.From.Trim(), ticket.CustomerAddress, StringComparison.OrdinalIgnoreCase);
        var run = Run.Start(session.RunId, ticket.Id, message, session.Mode, session.Scenario, email.Subject, ticket.Language, senderIsCustomer, session.Provenance);
        var running = new ActiveRun(session);
        await runs.AddAsync(run, cancellationToken);
        active.Add(run.Id, running);
        running.StartInBackground(
            run,
            () => session.Agent.StartAsync(ticket.Id, message, CancellationToken.None),
            ex => LogStartFailed(run.Id.Value, ticket.Id.Value, ex),
            started => runs.UpdateAsync(started));
        return new InboundEmailResult(InboundEmailStatus.Started, run.Id.Value, ticket.Id.Value, null);
    }

    /// <summary>How much of an email the agent reads, and the run keeps, in characters.</summary>
    internal const int MaxMessageLength = 20_000;

    internal const string CutMark = "\n[The rest of this message was cut: it is too long.]";

    // An email can be any size. The model reads, and is paid for, every character of it, and the
    // message is quoted under the reply: past the limit the rest is dropped, and marked as dropped.
    internal static string Fit(string? body)
    {
        if (body is null || body.Length <= MaxMessageLength)
            return body ?? "";

        // Not in the middle of a character made of two.
        var length = char.IsHighSurrogate(body[MaxMessageLength - 1]) ? MaxMessageLength - 1 : MaxMessageLength;

        return body[..length] + CutMark;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Run {RunId} for ticket {TicketId} failed to start")]
    private partial void LogStartFailed(string runId, string ticketId, Exception exception);
}
