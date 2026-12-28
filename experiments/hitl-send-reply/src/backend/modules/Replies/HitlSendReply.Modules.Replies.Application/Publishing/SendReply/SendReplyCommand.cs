using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Application.Publishing.SendReply;

/// <returns>What happened, as the agent is told it.</returns>
public sealed record SendReplyCommand(
    TicketId TicketId,
    string Text,
    string? CallId) : ICommand<string>;
