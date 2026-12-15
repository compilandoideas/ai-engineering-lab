using System.ComponentModel;
using System.Globalization;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Replies.Application.Publishing.SendReply;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using Microsoft.Extensions.AI;

namespace HitlSendReply.Modules.Replies.Infrastructure.Agent;

/// <summary>
/// Tools exposed to the support agent, as Microsoft Agent Framework functions. send_reply takes only ticket id and text: the recipient
/// and channel are resolved from the ticket, so the model cannot redirect a reply.
/// </summary>
public sealed class SupportTools(ITicketRepository tickets, ICommandHandler<SendReplyCommand, string> sender)
{
    [Description("Read the order facts of a ticket. Use them verbatim; do not invent facts.")]
    public async Task<string> GetTicket([Description("Ticket id, for example T-1001")] string ticketId)
    {
        var ticket = await tickets.FindAsync(ticketId);
        if (ticket is null)
        {
            return $"Ticket {ticketId} not found.";
        }

        var o = ticket.Order;
        return string.Create(CultureInfo.InvariantCulture,
            $"Ticket {ticket.Id}. Reply language: {(ticket.Language == Language.Es ? "Spanish" : "English")}. Order #{o.Id}. Status: {o.Status}. Shipped on: {o.ShippedOn?.ToString("yyyy-MM-dd") ?? "not shipped"}. " +
            $"Estimated delivery: {o.EstimatedDelivery?.ToString("yyyy-MM-dd") ?? "unknown"}. Total: {o.Total:0.00} {o.Currency}.");
    }

    [Description("Send a reply to the customer of a ticket. Recipient and channel are taken from the ticket.")]
    public Task<string> SendReply(
        [Description("Ticket id, for example T-1001")] string ticketId,
        [Description("Exact text of the reply")] string text)
        => Send(ticketId, text, FunctionInvokingChatClient.CurrentContext?.CallContent.CallId);

    /// <summary>The one send path, shared with a reviewer's edited text. See <see cref="SendReplyCommand"/>.</summary>
    public async Task<string> Send(string ticketId, string text, string? callId) =>
        (await sender.Handle(new SendReplyCommand(ticketId, text, callId), CancellationToken.None)).Value;

    public IList<AITool> AsAITools() =>
    [
        AIFunctionFactory.Create(GetTicket, name: "get_ticket"),
        new ApprovalRequiredAIFunction(AIFunctionFactory.Create(SendReply, name: SendReplyArguments.ToolName)),
    ];
}
