using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Replies.Domain.Publishing;

namespace HitlSendReply.Modules.Replies.Application.Publishing.ApplyVerdict;

/// <summary>A checked verdict on one pending review (see <see cref="CheckEdit.CheckEditQuery"/>).</summary>
public sealed record ApplyVerdictCommand(
    ApprovalPrompt Prompt,
    HumanVerdict Verdict) : ICommand<AgentAnswer>;
