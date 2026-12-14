using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Replies.Domain.Publishing;

namespace HitlSendReply.Modules.Replies.Application.Publishing.CheckEdit;

/// <summary>A reviewer's verdict, checked before the review is taken.</summary>
public sealed record CheckEditQuery(
    ApprovalPrompt Prompt,
    HumanVerdict Verdict) : IQuery<HumanVerdict>;
