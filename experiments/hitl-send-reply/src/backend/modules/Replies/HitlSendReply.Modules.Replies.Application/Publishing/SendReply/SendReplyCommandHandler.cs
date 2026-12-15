using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Replies.Application.Abstractions.Approval;
using HitlSendReply.Modules.Replies.Application.Abstractions.Audit;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Gateway;

namespace HitlSendReply.Modules.Replies.Application.Publishing.SendReply;

/// <summary>
/// The one send path: the agent's send_reply and a reviewer's edited text both go through it, so
/// both need the exact text authorized in the ledger. Recipient and channel come from the ticket.
/// </summary>
internal sealed class SendReplyCommandHandler(
    ITicketRepository tickets,
    IReplyGateway gateway,
    IApprovalLedger ledger,
    IAuditLog audit)
    : ICommandHandler<SendReplyCommand, string>
{
    public async Task<Result<string>> Handle(SendReplyCommand command, CancellationToken cancellationToken)
    {
        var (ticketId, text, callId) = (command.TicketId, command.Text, command.CallId);
        var key = ReplyKey.For(ticketId, text);
        var ticket = await tickets.FindAsync(ticketId, cancellationToken);

        if (ticket is null)
        {
            await audit.RecordAsync("send-refused", callId, ticketId, key.TextHash, reason: "Unknown ticket.",
                cancellationToken: cancellationToken);
            return "NOT SENT: unknown ticket.";
        }

        // Defense in depth: the agent framework already gated this call, but the send itself only
        // publishes text that the policy or a named human authorized, byte for byte.
        if (await ledger.FindAuthorizerAsync(key, cancellationToken) is not { } authorizedBy)
        {
            await audit.RecordAsync("send-refused", callId, ticketId, key.TextHash, ticket.CustomerAddress, ticket.Channel.ToString(),
                reason: "This exact text was not authorized.", cancellationToken: cancellationToken);
            return "NOT SENT: this exact text was not authorized.";
        }

        if (!await gateway.TrySendAsync(key, ticket.CustomerAddress, ticket.Channel, text, cancellationToken))
        {
            await audit.RecordAsync("send-duplicate", callId, ticketId, key.TextHash, ticket.CustomerAddress, ticket.Channel.ToString(),
                reason: "Idempotency key already used.", actor: authorizedBy, cancellationToken: cancellationToken);
            return "NOT SENT: this reply was already sent.";
        }

        await audit.RecordAsync("sent", callId, ticketId, key.TextHash, ticket.CustomerAddress, ticket.Channel.ToString(),
            actor: authorizedBy, cancellationToken: cancellationToken);
        return $"SENT to the customer via {ticket.Channel}.";
    }
}
