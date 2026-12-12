using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Publishing;

/// <summary>What the policy decided for a draft, at which stage, and why.</summary>
public sealed class PolicyDecision : ValueObject
{
    private PolicyDecision(PolicyOutcome outcome, PolicyStage stage, string reason)
    {
        Outcome = outcome;
        Stage = stage;
        Reason = reason;
    }

    public PolicyOutcome Outcome { get; }

    public PolicyStage Stage { get; }

    public string Reason { get; }

    public static PolicyDecision Block(PolicyStage stage, string reason) => new(PolicyOutcome.Block, stage, reason);

    public static PolicyDecision Human(PolicyStage stage, string reason) => new(PolicyOutcome.NeedsHuman, stage, reason);

    public static PolicyDecision Auto(string reason) => new(PolicyOutcome.AutoSend, PolicyStage.Judge, reason);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Outcome;
        yield return Stage;
        yield return Reason;
    }
}
