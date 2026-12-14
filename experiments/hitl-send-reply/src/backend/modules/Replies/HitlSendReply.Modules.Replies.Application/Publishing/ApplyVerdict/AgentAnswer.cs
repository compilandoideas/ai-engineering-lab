namespace HitlSendReply.Modules.Replies.Application.Publishing.ApplyVerdict;

/// <summary>What the agent is told about its proposed send after a person decided.</summary>
public sealed record AgentAnswer(
    bool Approved,
    string Reason);
