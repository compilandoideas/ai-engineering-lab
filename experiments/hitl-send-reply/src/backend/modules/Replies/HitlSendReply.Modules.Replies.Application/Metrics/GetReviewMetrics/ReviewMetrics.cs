using HitlSendReply.Contracts.Replies.Metrics;
using HitlSendReply.Modules.Replies.Application.Abstractions.Metrics;

namespace HitlSendReply.Modules.Replies.Application.Metrics.GetReviewMetrics;

/// <summary>
/// Turns the audit into the numbers that say whether the agent is getting better or worse. A draft
/// is one send_reply call of one run; the policy's first decision on it counts, and so does the
/// first thing a person did with it. What still waits for a person is read from the open runs. The share a person edits or rejects is the one to watch: it is
/// the agent's error rate as the reviewers see it, measured without a labeled set.
/// </summary>
internal static class ReviewMetrics
{
    private const string PolicyDecision = "policy-decision";
    private const string Approved = "human-approved";
    private const string Edited = "human-edited";
    private const string Rejected = "human-rejected";

    public static ReviewMetricsDto From(IReadOnlyList<ReviewEvent> events, RunTotals totals)
    {
        var drafts = events
            .Where(e => e.CallId is not null)
            .GroupBy(e => (e.RunId, e.CallId))
            .Select(Draft.From)
            .Where(d => d.Decision is not null)
            .ToList();

        var reviewed = drafts.Where(d => d.Verdict is not null).ToList();
        var edited = reviewed.Count(d => d.Verdict!.Event == Edited);
        var rejected = reviewed.Count(d => d.Verdict!.Event == Rejected);
        var autoSent = drafts.Count(d => d.Decision!.Outcome == "AutoSend");
        var toReview = drafts.Where(d => d.Decision!.Outcome == "NeedsHuman").ToList();

        return new ReviewMetricsDto(
            drafts.Count,
            autoSent,
            toReview.Count,
            drafts.Count(d => d.Decision!.Outcome == "Block"),
            reviewed.Count(d => d.Verdict!.Event == Approved),
            edited,
            rejected,
            totals.PendingReviews,
            Rate(autoSent, drafts.Count),
            Rate(edited, reviewed.Count),
            Rate(rejected, reviewed.Count),
            Median([.. reviewed.Select(d => (d.Verdict!.At - d.Decision!.At).TotalSeconds)]),
            [.. toReview
                .GroupBy(d => d.Decision!.Stage ?? "")
                .Select(stage => new ReviewReasonDto(stage.Key, stage.Count()))
                .OrderByDescending(reason => reason.Drafts)
                .ThenBy(reason => reason.Stage, StringComparer.Ordinal)],
            new ModelTotalsDto(
                totals.Runs,
                totals.LiveRuns,
                totals.FailedRuns,
                totals.Calls,
                totals.InputTokens,
                totals.OutputTokens,
                totals.Milliseconds));
    }

    private static double Rate(int part, int whole) => whole == 0 ? 0 : (double)part / whole;

    private static double? Median(List<double> values)
    {
        if (values.Count == 0)
            return null;

        values.Sort();
        var middle = values.Count / 2;

        return values.Count % 2 == 1 ? values[middle] : (values[middle - 1] + values[middle]) / 2;
    }

    private sealed record Draft(
        ReviewEvent? Decision,
        ReviewEvent? Verdict)
    {
        public static Draft From(IEnumerable<ReviewEvent> events)
        {
            var inOrder = events.OrderBy(e => e.At).ToList();

            return new Draft(
                inOrder.FirstOrDefault(e => e.Event == PolicyDecision),
                inOrder.FirstOrDefault(e => e.Event is Approved or Edited or Rejected));
        }
    }
}
