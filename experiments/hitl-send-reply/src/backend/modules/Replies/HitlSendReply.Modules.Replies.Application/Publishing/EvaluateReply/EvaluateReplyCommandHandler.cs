using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Replies.Application.Abstractions.Approval;
using HitlSendReply.Modules.Replies.Application.Abstractions.Audit;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Services;

namespace HitlSendReply.Modules.Replies.Application.Publishing.EvaluateReply;

/// <summary>
/// The policy's decision on one send_reply call, recorded in the audit. An AutoSend authorizes that
/// exact text in the ledger, so the send path accepts it.
/// </summary>
internal sealed class EvaluateReplyCommandHandler(
    IPublishPolicy policy,
    IApprovalLedger ledger,
    IAuditLog audit,
    ITicketRepository tickets)
    : ICommandHandler<EvaluateReplyCommand, PolicyDecision>
{
    public async Task<Result<PolicyDecision>> Handle(EvaluateReplyCommand command, CancellationToken cancellationToken)
    {
        if (command.Reply is not { } reply)
        {
            var invalid = PolicyDecision.Block(PolicyStage.Ticket, "send_reply was called without ticketId and text.");
            await audit.RecordAsync("policy-decision", command.CallId, "?", "", outcome: invalid.Outcome.ToString(),
                stage: invalid.Stage.ToString(), reason: invalid.Reason, actor: "policy", cancellationToken: cancellationToken);
            return invalid;
        }

        var decision = await policy.EvaluateAsync(reply, cancellationToken);
        var ticket = await tickets.FindAsync(reply.TicketId, cancellationToken);

        await audit.RecordAsync("policy-decision", command.CallId, reply.TicketId, reply.Key.TextHash,
            ticket?.CustomerAddress, ticket?.Channel.ToString(), decision.Outcome.ToString(),
            decision.Stage.ToString(), decision.Reason, actor: "policy", cancellationToken: cancellationToken);

        if (decision.Outcome == PolicyOutcome.AutoSend)
        {
            await ledger.AuthorizeAsync(reply.Key, "policy", cancellationToken);
        }

        return decision;
    }
}
