using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Contracts.Replies.Tickets;

namespace HitlSendReply.Modules.Replies.Application.Tickets.ListTickets;

/// <summary>The sample tickets in one language: the inbox offers them as senders for a new email.</summary>
public sealed record ListTicketsQuery(string? Lang) : IQuery<IReadOnlyList<TicketDto>>;
