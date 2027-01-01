using System.ComponentModel;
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
public sealed class SupportTools(
    ITicketRepository tickets,
    ICommandHandler<SendReplyCommand, string> sender,
    IRunRepository? runs = null,
    TicketId? runTicketId = null)
{
    // The run was opened for one ticket. The model writes the ticket id in every call, and a message
    // can ask it to write another: nothing of another ticket is read, and nothing is sent to it.
    private bool IsAnotherTicket(string ticketId) =>
        runTicketId is { } own && !own.Matches(new TicketId(ticketId));

    // The ticket as the system knows it. The model may write "t-1001 ": once it names this run's
    // ticket, the run's own id is used, so the ticket is found and the approval matches the send.
    private TicketId Own(string ticketId) => runTicketId ?? new TicketId(ticketId.Trim());

    private static string NotThisRun(string ticketId) => $"Ticket {ticketId} is not the ticket of this conversation.";

    [Description("Read a ticket: the customer's name, the reply language, the orders of its customer without their products, and what was said earlier on the ticket. Use the facts verbatim; do not invent facts.")]
    public async Task<string> GetTicket([Description("Ticket id, for example T-1001")] string ticketId)
    {
        if (IsAnotherTicket(ticketId))
            return NotThisRun(ticketId);

        var ticket = await tickets.FindAsync(Own(ticketId));

        if (ticket is null)
            return $"Ticket {ticketId} not found.";

        var language = ticket.Language == Language.Es ? "Spanish" : "English";
        var header = ticket.CustomerName.Length == 0
            ? $"Ticket {ticket.Id}. Reply language: {language}."
            : $"Ticket {ticket.Id}. Customer name: {ticket.CustomerName}. Reply language: {language}.";
        var orders = ticket.Orders.Count switch
        {
            0 => $"{header} The customer has no orders.",
            1 => $"{header} {OrderText.Summary(ticket.Orders[0])}",
            _ => $"{header} The customer has {ticket.Orders.Count} orders, most recent first:\n{string.Join("\n", ticket.Orders.Select(OrderText.Summary))}",
        };

        // What was already said on the ticket, when it has been answered before.
        var earlier = runs is null ? "" : ConversationText.Earlier(await runs.ListForTicketAsync(ticket.Id, ticket.Language));

        return earlier.Length == 0 ? orders : $"{orders}\n{earlier}";
    }

    [Description("Read one order of the ticket's customer with its products: quantity, name, price each and subtotal.")]
    public async Task<string> GetOrder(
        [Description("Ticket id, for example T-1001")] string ticketId,
        [Description("Order number as get_ticket returned it, for example A-1042")] string orderNumber)
    {
        if (IsAnotherTicket(ticketId))
            return NotThisRun(ticketId);

        var ticket = await tickets.FindAsync(Own(ticketId));

        if (ticket is null)
            return $"Ticket {ticketId} not found.";

        // Only this customer's orders are reachable: the number is looked up inside the ticket, never across customers.
        var number = orderNumber.Trim().TrimStart('#');
        return ticket.Orders.FirstOrDefault(o => string.Equals(o.Id, number, StringComparison.OrdinalIgnoreCase)) is { } order
            ? OrderText.Detail(order)
            : $"Order {number} is not one of the orders of ticket {ticket.Id}.";
    }

    [Description("Send a reply to the customer of a ticket. Recipient and channel are taken from the ticket.")]
    public Task<string> SendReply(
        [Description("Ticket id, for example T-1001")] string ticketId,
        [Description("Exact text of the reply")] string text)
        => IsAnotherTicket(ticketId)
            ? Task.FromResult(NotThisRun(ticketId))
            : Send(ticketId, text, FunctionInvokingChatClient.CurrentContext?.CallContent.CallId);

    /// <summary>The one send path, shared with a reviewer's edited text. See <see cref="SendReplyCommand"/>.</summary>
    public async Task<string> Send(string ticketId, string text, string? callId) =>
        (await sender.Handle(new SendReplyCommand(Own(ticketId), text, callId), CancellationToken.None)).Value;

    public IList<AITool> AsAITools() =>
    [
        AIFunctionFactory.Create(GetTicket, name: "get_ticket"),
        AIFunctionFactory.Create(GetOrder, name: "get_order"),
        new ApprovalRequiredAIFunction(AIFunctionFactory.Create(SendReply, name: SendReplyArguments.ToolName)),
    ];
}
