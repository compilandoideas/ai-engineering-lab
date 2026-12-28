using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Application.Tickets.OpenTicket;

/// <summary>
/// Opens the email ticket of a customer, so what they write finds a ticket to be answered on.
/// Language is "en" or "es". Returns the ticket id.
/// </summary>
public sealed record OpenTicketCommand(
    string CustomerAddress,
    string Language)
    : ICommand<TicketId>;
