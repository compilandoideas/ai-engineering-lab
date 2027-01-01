namespace HitlSendReply.Contracts.Replies.Runs;

public sealed record RunDto(
    string RunId,
    RunMode Mode,
    int? Scenario,
    string TicketId,
    string CustomerMessage,
    RunStatus Status,
    IReadOnlyList<PendingReviewDto> PendingReviews,
    IReadOnlyList<SentReplyDto> Sent,
    IReadOnlyList<AuditEntryDto> Audit,
    string AgentReply,
    string? Error = null,
    ModelUsageDto? Usage = null,
    RunProvenanceDto? Provenance = null);

/// <summary>
/// Which models answered in the run and a fingerprint of the instructions they were given. All
/// empty when a designed case played the agent.
/// </summary>
public sealed record RunProvenanceDto(
    string AgentModel,
    string JudgeModel,
    string PromptVersion);

/// <summary>
/// What the run asked of the models, agent and judge together: calls, tokens sent and received, and
/// the time spent waiting for them. All zero when a designed case played the agent.
/// </summary>
public sealed record ModelUsageDto(
    int Calls,
    long InputTokens,
    long OutputTokens,
    long Milliseconds);
