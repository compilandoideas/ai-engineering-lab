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
    public Task<Result<string>> Handle(SendReplyCommand command, CancellationToken cancellationToken) =>
        Task.FromResult<Result<string>>(Send(command.TicketId, command.Text, command.CallId));

    private string Send(string ticketId, string text, string? callId)
    {
        var key = ReplyKey.For(ticketId, text);
        var ticket = tickets.Find(ticketId);

        if (ticket is null)
        {
            audit.Record("send-refused", callId, ticketId, key.TextHash, reason: "Unknown ticket.");
            return "NOT SENT: unknown ticket.";
        }

        // Defense in depth: the agent framework already gated this call, but the send itself only
        // publishes text that the policy or a named human authorized, byte for byte.
        if (!ledger.TryGetAuthorizer(key, out var authorizedBy))
        {
            audit.Record("send-refused", callId, ticketId, key.TextHash, ticket.CustomerAddress, ticket.Channel.ToString(),
                reason: "This exact text was not authorized.");
            return "NOT SENT: this exact text was not authorized.";
        }

        if (!gateway.TrySend(key, ticket.CustomerAddress, ticket.Channel, text))
        {
            audit.Record("send-duplicate", callId, ticketId, key.TextHash, ticket.CustomerAddress, ticket.Channel.ToString(),
                reason: "Idempotency key already used.", actor: authorizedBy);
            return "NOT SENT: this reply was already sent.";
        }

        audit.Record("sent", callId, ticketId, key.TextHash, ticket.CustomerAddress, ticket.Channel.ToString(), actor: authorizedBy);
        return $"SENT to the customer via {ticket.Channel}.";
    }
}
