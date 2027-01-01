namespace HitlSendReply.Modules.Replies.Application.Abstractions.Metrics;

/// <summary>
/// What every run left behind, read for counting: each decision of the policy and of a person, and
/// the totals of the runs. The experiment reads all of it on each request; with real traffic this is
/// a query that aggregates in the database, or a table filled as the events happen.
/// </summary>
public interface IReviewRecords
{
    Task<IReadOnlyList<ReviewEvent>> EventsAsync(CancellationToken cancellationToken = default);

    Task<RunTotals> RunTotalsAsync(CancellationToken cancellationToken = default);
}

/// <summary>One audit entry as the metrics need it: which draft of which run, what happened and when.</summary>
public sealed record ReviewEvent(
    string RunId,
    string? CallId,
    DateTimeOffset At,
    string Event,
    string? Outcome,
    string? Stage);

public sealed record RunTotals(
    int Runs,
    int LiveRuns,
    int FailedRuns,
    int PendingReviews,
    int Calls,
    long InputTokens,
    long OutputTokens,
    long Milliseconds)
{
    public static readonly RunTotals None = new(0, 0, 0, 0, 0, 0, 0, 0);
}
