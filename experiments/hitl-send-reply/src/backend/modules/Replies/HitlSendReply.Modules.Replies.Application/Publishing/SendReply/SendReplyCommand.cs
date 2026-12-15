using HitlSendReply.Common.Application.Messaging;

namespace HitlSendReply.Modules.Replies.Application.Publishing.SendReply;

/// <returns>What happened, as the agent is told it.</returns>
public sealed record SendReplyCommand(
    string TicketId,
    string Text,
    string? CallId) : ICommand<string>;
