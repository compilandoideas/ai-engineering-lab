using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using Xunit;

namespace HitlSendReply.Modules.Replies.UnitTests.Runs;

/// <summary>The run aggregate on its own: what it accepts and the events it raises.</summary>
public class RunTests
{
    private static readonly ApprovalPrompt Pending = ApprovalPrompt.Create(
        "call-1", "T-1002", "li.wang@example.com", Channel.Email, "Agent draft.", PolicyDecision.Human(PolicyStage.Judge, "Commitment."));

    private static Run AwaitingReview()
    {
        var run = Run.Start("run-1", "T-1002", "The package arrived damaged.");
        run.Advance(awaitingReview: true, [Pending], "", []);
        return run;
    }

    private static SentReply Sent(string text) =>
        SentReply.Create(ReplyKey.For("T-1002", text), "li.wang@example.com", Channel.Email, text, DateTimeOffset.UtcNow);

    [Fact]
    public void A_run_that_has_not_started_takes_no_review()
    {
        var run = Run.Start("run-1", "T-1002", "hi");

        Assert.Equal("Runs.Starting", run.CanReview("call-1").Error.Code);
    }

    [Fact]
    public void A_run_that_failed_to_start_says_why_when_reviewed()
    {
        var run = Run.Start("run-1", "T-1002", "hi");
        run.Fail("Model unavailable.");

        Assert.Equal((RunStatus.Failed, "Model unavailable."), (run.Status, run.CanReview("call-1").Error.Description));
    }

    [Fact]
    public void Only_a_pending_review_can_be_taken()
    {
        var run = AwaitingReview();

        Assert.True(run.CanReview("call-1").IsSuccess);
        Assert.Equal("Runs.NoPendingReview", run.CanReview("call-9").Error.Code);
    }

    [Fact]
    public void Each_delivery_raises_ReplySent_once()
    {
        var run = AwaitingReview();
        var first = Sent("First reply.");

        run.Advance(awaitingReview: false, [], "Done.", [first]);
        run.Advance(awaitingReview: false, [], "Done.", [first, Sent("Second reply.")]);

        var sent = run.DomainEvents.OfType<ReplySentDomainEvent>().ToList();
        Assert.Equal(2, sent.Count);
        Assert.Equal([first.Key.TextHash, ReplyKey.For("T-1002", "Second reply.").TextHash], sent.Select(e => e.TextHash));
        Assert.Equal((RunStatus.Completed, 2), (run.Status, run.Sent.Count));
    }

    [Fact]
    public void An_approval_raises_ReplyApproved_and_an_edit_is_marked()
    {
        var approved = AwaitingReview();
        approved.RecordVerdict("call-1", HumanVerdict.Approve("ana"));
        var edited = AwaitingReview();
        edited.RecordVerdict("call-1", HumanVerdict.Edit("ana", "Ana's version."));

        Assert.False(Assert.IsType<ReplyApprovedDomainEvent>(Assert.Single(approved.DomainEvents)).Edited);
        Assert.True(Assert.IsType<ReplyApprovedDomainEvent>(Assert.Single(edited.DomainEvents)).Edited);
    }

    [Fact]
    public void A_rejection_raises_ReplyRejected_with_the_reason()
    {
        var run = AwaitingReview();

        run.RecordVerdict("call-1", HumanVerdict.Reject("luis", "Wrong tone."));

        var rejected = Assert.IsType<ReplyRejectedDomainEvent>(Assert.Single(run.DomainEvents));
        Assert.Equal(("call-1", "luis", "Wrong tone."), (rejected.CallId, rejected.Reviewer, rejected.Reason));
    }
}
