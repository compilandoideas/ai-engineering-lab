namespace HitlSendReply.Modules.Replies.Application.Publishing;

public sealed record PublishPolicyOptions(
    string AgentName,
    TimeSpan JudgeTimeout);
