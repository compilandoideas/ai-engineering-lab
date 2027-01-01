using HitlSendReply.Contracts.Replies.Metrics;
using HitlSendReply.Modules.Replies.Application.Abstractions.Metrics;
using HitlSendReply.Modules.Replies.Application.Metrics.GetReviewMetrics;
using Xunit;

namespace HitlSendReply.Modules.Replies.UnitTests.Metrics;

/// <summary>
/// The agent's numbers come from the audit: what went out alone, what a person approved, changed or
/// stopped, and how long a draft waited.
/// </summary>
public sealed class ReviewMetricsTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 12, 9, 0, 0, TimeSpan.Zero);

    private static ReviewEvent Decision(string run, string call, string outcome, string stage, int second = 0) =>
        new(run, call, Start.AddSeconds(second), "policy-decision", outcome, stage);

    private static ReviewEvent Human(string run, string call, string what, int second) =>
        new(run, call, Start.AddSeconds(second), $"human-{what}", null, null);

    [Fact]
    public void With_no_runs_every_number_is_zero_and_no_rate_divides_by_zero()
    {
        var metrics = ReviewMetrics.From([], RunTotals.None);

        Assert.Equal(0, metrics.Drafts);
        Assert.Equal(0, metrics.AutoSendRate);
        Assert.Equal(0, metrics.EditRate);
        Assert.Equal(0, metrics.RejectionRate);
        Assert.Null(metrics.MedianSecondsToReview);
        Assert.Empty(metrics.ReviewReasons);
    }

    [Fact]
    public void Each_draft_is_counted_once_by_what_the_policy_and_the_person_did_with_it()
    {
        ReviewEvent[] events =
        [
            Decision("run-1", "call-1", "AutoSend", "Judge"),
            Decision("run-2", "call-1", "NeedsHuman", "Facts"),
            Human("run-2", "call-1", "approved", 30),
            Decision("run-3", "call-1", "NeedsHuman", "Judge"),
            Human("run-3", "call-1", "edited", 90),
            Decision("run-4", "call-1", "NeedsHuman", "Judge"),
            Human("run-4", "call-1", "rejected", 60),
            Decision("run-4", "call-2", "NeedsHuman", "History", 61),
            Decision("run-5", "call-1", "Block", "Ticket"),
        ];

        var metrics = ReviewMetrics.From(events, RunTotals.None with { PendingReviews = 1 });

        Assert.Equal(6, metrics.Drafts);
        Assert.Equal(1, metrics.AutoSent);
        Assert.Equal(4, metrics.SentToReview);
        Assert.Equal(1, metrics.Blocked);
        Assert.Equal(1, metrics.ApprovedAsWritten);
        Assert.Equal(1, metrics.Edited);
        Assert.Equal(1, metrics.Rejected);
        Assert.Equal(1, metrics.AwaitingReview);
        Assert.Equal(1.0 / 6, metrics.AutoSendRate, 6);
        Assert.Equal(1.0 / 3, metrics.EditRate, 6);
        Assert.Equal(1.0 / 3, metrics.RejectionRate, 6);
    }

    [Fact]
    public void The_same_call_id_in_two_runs_is_two_drafts()
    {
        ReviewEvent[] events =
        [
            Decision("run-1", "call-1", "NeedsHuman", "Judge"),
            Decision("run-2", "call-1", "NeedsHuman", "Judge"),
            Human("run-2", "call-1", "approved", 10),
        ];

        var metrics = ReviewMetrics.From(events, RunTotals.None);

        Assert.Equal(2, metrics.Drafts);
        Assert.Equal(1, metrics.ApprovedAsWritten);
    }

    [Fact]
    public void What_waits_for_a_person_is_what_the_open_runs_say_not_what_the_audit_left()
    {
        // The run of this decision was closed (the API restarted): nobody can review it any more.
        ReviewEvent[] events = [Decision("closed-run", "call-1", "NeedsHuman", "Judge")];

        Assert.Equal(0, ReviewMetrics.From(events, RunTotals.None).AwaitingReview);
        Assert.Equal(2, ReviewMetrics.From(events, RunTotals.None with { PendingReviews = 2 }).AwaitingReview);
    }

    [Fact]
    public void A_draft_decided_twice_counts_by_its_first_decision()
    {
        ReviewEvent[] events =
        [
            Decision("run-1", "call-1", "NeedsHuman", "Judge"),
            Decision("run-1", "call-1", "AutoSend", "Approval", 40),
        ];

        var metrics = ReviewMetrics.From(events, RunTotals.None);

        Assert.Equal(1, metrics.Drafts);
        Assert.Equal(0, metrics.AutoSent);
        Assert.Equal(1, metrics.SentToReview);
    }

    [Fact]
    public void The_time_to_review_is_the_median_wait_between_the_decision_and_the_verdict()
    {
        ReviewEvent[] odd =
        [
            Decision("run-1", "call-1", "NeedsHuman", "Judge"),
            Human("run-1", "call-1", "approved", 10),
            Decision("run-2", "call-1", "NeedsHuman", "Judge"),
            Human("run-2", "call-1", "approved", 600),
            Decision("run-3", "call-1", "NeedsHuman", "Judge"),
            Human("run-3", "call-1", "rejected", 40),
        ];
        ReviewEvent[] even = [.. odd.Take(4)];

        Assert.Equal(40, ReviewMetrics.From(odd, RunTotals.None).MedianSecondsToReview);
        Assert.Equal(305, ReviewMetrics.From(even, RunTotals.None).MedianSecondsToReview);
    }

    [Fact]
    public void The_reasons_say_which_stage_sends_most_drafts_to_a_person()
    {
        ReviewEvent[] events =
        [
            Decision("run-1", "call-1", "NeedsHuman", "Judge"),
            Decision("run-2", "call-1", "NeedsHuman", "Facts"),
            Decision("run-3", "call-1", "NeedsHuman", "Judge"),
            Decision("run-4", "call-1", "AutoSend", "Judge"),
        ];

        var metrics = ReviewMetrics.From(events, RunTotals.None);

        Assert.Equal([new ReviewReasonDto("Judge", 2), new ReviewReasonDto("Facts", 1)], metrics.ReviewReasons);
    }

    [Fact]
    public void Entries_that_are_not_about_a_draft_are_left_out()
    {
        ReviewEvent[] events =
        [
            new("run-1", null, Start, "policy-decision", "Block", "Ticket"),
            new("run-1", "call-1", Start, "sent", null, null),
        ];

        Assert.Equal(0, ReviewMetrics.From(events, RunTotals.None).Drafts);
    }

    [Fact]
    public void The_model_totals_are_passed_on_as_they_were_read()
    {
        var metrics = ReviewMetrics.From([], new RunTotals(7, 3, 1, 2, 14, 5200, 810, 9400));

        Assert.Equal(new ModelTotalsDto(7, 3, 1, 14, 5200, 810, 9400), metrics.Models);
    }
}
