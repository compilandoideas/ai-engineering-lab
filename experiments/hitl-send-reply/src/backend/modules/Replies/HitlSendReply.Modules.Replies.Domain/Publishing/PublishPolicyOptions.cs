namespace HitlSendReply.Modules.Replies.Domain.Publishing;

public sealed record PublishPolicyOptions(
    string AgentName,
    TimeSpan JudgeTimeout);
