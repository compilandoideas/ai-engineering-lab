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
    string? Error = null);
