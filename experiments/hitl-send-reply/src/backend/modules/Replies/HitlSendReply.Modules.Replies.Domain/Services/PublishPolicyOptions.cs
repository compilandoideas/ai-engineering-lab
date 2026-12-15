using HitlSendReply.Modules.Replies.Domain.Publishing;

namespace HitlSendReply.Modules.Replies.Domain.Services;

public sealed record PublishPolicyOptions(
    string AgentName,
    TimeSpan JudgeTimeout);
