using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Contracts.Replies.Tickets;

namespace HitlSendReply.Modules.Replies.Application.Tickets.ListTickets;

/// <summary>The tickets in one language, each with its customer's orders: the inbox offers them as senders for a new email.</summary>
public sealed record ListTicketsQuery(string? Lang) : IQuery<IReadOnlyList<TicketDto>>;
