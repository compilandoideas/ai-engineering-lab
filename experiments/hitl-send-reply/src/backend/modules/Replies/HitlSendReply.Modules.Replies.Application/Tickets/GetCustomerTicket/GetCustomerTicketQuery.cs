using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Contracts.Replies.Tickets;

namespace HitlSendReply.Modules.Replies.Application.Tickets.GetCustomerTicket;

/// <summary>
/// The ticket of one customer, by the address they write from, with their orders: what the
/// customer's own mail client shows them. Nothing about anyone else.
/// </summary>
public sealed record GetCustomerTicketQuery(string Address) : IQuery<TicketDto>;
