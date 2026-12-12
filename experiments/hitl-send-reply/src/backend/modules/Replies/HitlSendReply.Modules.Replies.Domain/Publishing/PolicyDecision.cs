namespace HitlSendReply.Modules.Replies.Domain.Publishing;

public sealed record PolicyDecision(PolicyOutcome Outcome, PolicyStage Stage, string Reason)
{
    public static PolicyDecision Block(PolicyStage stage, string reason) => new(PolicyOutcome.Block, stage, reason);

    public static PolicyDecision Human(PolicyStage stage, string reason) => new(PolicyOutcome.NeedsHuman, stage, reason);

    public static PolicyDecision Auto(string reason) => new(PolicyOutcome.AutoSend, PolicyStage.Judge, reason);
}
