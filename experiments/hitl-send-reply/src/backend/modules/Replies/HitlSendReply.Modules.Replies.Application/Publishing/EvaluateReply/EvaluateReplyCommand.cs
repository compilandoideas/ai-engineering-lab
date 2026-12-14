using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Replies.Domain.Publishing;

namespace HitlSendReply.Modules.Replies.Application.Publishing.EvaluateReply;

/// <param name="Reply">Null when the agent's call did not carry a ticket id and a text.</param>
public sealed record EvaluateReplyCommand(
    string CallId,
    ProposedReply? Reply) : ICommand<PolicyDecision>;
