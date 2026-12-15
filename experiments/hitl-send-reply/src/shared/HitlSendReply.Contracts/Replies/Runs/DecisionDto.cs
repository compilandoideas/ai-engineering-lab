namespace HitlSendReply.Contracts.Replies.Runs;

/// <summary>What the policy decided and why. Outcome: Block, NeedsHuman or AutoSend.</summary>
public sealed record DecisionDto(
    string Outcome,
    string Stage,
    string Reason);
