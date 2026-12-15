using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Replies.Domain.Publishing;

namespace HitlSendReply.Modules.Replies.Application.Publishing.ApplyVerdict;

/// <summary>A person's verdict on one pending review.</summary>
public sealed record ApplyVerdictCommand(
    ApprovalPrompt Prompt,
    HumanVerdict Verdict) : ICommand<ApplyVerdictResponse>;
