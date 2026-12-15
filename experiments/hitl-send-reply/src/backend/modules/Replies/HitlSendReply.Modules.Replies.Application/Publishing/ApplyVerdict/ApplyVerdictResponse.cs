namespace HitlSendReply.Modules.Replies.Application.Publishing.ApplyVerdict;

/// <summary>What the agent is told about its proposed send after a person decided.</summary>
public sealed record ApplyVerdictResponse(
    bool Approved,
    string Reason);
