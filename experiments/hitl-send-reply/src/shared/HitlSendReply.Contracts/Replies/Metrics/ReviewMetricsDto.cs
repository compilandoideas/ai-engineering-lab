namespace HitlSendReply.Contracts.Replies.Metrics;

/// <summary>
/// How the agent is doing, counted from what people and the policy decided: how many drafts went out
/// on their own, how many a person had to change or stop, how long a draft waited, and what the
/// models were asked. Rates are between 0 and 1, and 0 when there is nothing to divide by.
/// </summary>
public sealed record ReviewMetricsDto(
    int Drafts,
    int AutoSent,
    int SentToReview,
    int Blocked,
    int ApprovedAsWritten,
    int Edited,
    int Rejected,
    int AwaitingReview,
    double AutoSendRate,
    double EditRate,
    double RejectionRate,
    double? MedianSecondsToReview,
    IReadOnlyList<ReviewReasonDto> ReviewReasons,
    ModelTotalsDto Models);

/// <summary>How many drafts a stage of the policy sent to a person (Facts, Judge, History, Error...).</summary>
public sealed record ReviewReasonDto(
    string Stage,
    int Drafts);

/// <summary>What every run together asked of the models. Runs played by a designed case ask nothing.</summary>
public sealed record ModelTotalsDto(
    int Runs,
    int LiveRuns,
    int FailedRuns,
    int Calls,
    long InputTokens,
    long OutputTokens,
    long Milliseconds);
