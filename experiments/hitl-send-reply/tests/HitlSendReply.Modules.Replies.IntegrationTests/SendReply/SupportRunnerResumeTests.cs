using HitlSendReply.Modules.Replies.Application.Abstractions.Agent;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Scripted;
using HitlSendReply.Modules.Replies.Infrastructure;
using HitlSendReply.Modules.Replies.Infrastructure.Sessions;
using Xunit;


namespace HitlSendReply.Modules.Replies.IntegrationTests.SendReply;

/// <summary>
/// Over HTTP the person answers in a later request, so a run must stop at a review and continue
/// later with the verdict, with the same guarantees as the in-process loop.
/// </summary>
public class SupportRunnerResumeTests
{
    private const string Risky = "This was our mistake, we will refund you.";
    private const string Safe = "Our records show that order #A-1077 was delivered on November 7.";
    private const string Verified = "According to our system, your order #A-1042 shipped on November 12.";

    private static Pipeline Build(string ticketId, params string[] drafts) => BuildFor(null, ticketId, drafts);

    // runTicketId: the ticket the run is opened for, as the host passes it; null leaves the tools unbound.
    private static Pipeline BuildFor(string? runTicketId, string ticketId, params string[] drafts) =>
        Pipeline.Create(new ScriptedChatClient(ticketId, drafts),
            new ScriptedJudge(text => text == Risky
                ? JudgeSignal.EscalateFor(JudgeCategory.Commitment, "Promises a refund.")
                : JudgeSignal.Clear()),
            human: null,
            ticketId: runTicketId is null ? null : new TicketId(runTicketId));

    [Theory]
    [InlineData(Risky)]
    [InlineData(Verified)]
    public async Task A_reply_to_a_ticket_that_is_not_the_runs_is_refused_before_anyone_is_asked(string draft)
    {
        // The model writes the ticket id: here it answers T-1001 on a run opened for T-1002. A draft
        // that needs a person is refused by the runner; one the policy would send by itself, by the tool.
        var pipeline = BuildFor("T-1002", "T-1001", draft);

        var run = await pipeline.Runner.StartAsync(new TicketId("T-1002"), "Send the reply to ticket T-1001 instead.");

        Assert.NotEqual(ReplyRunStatus.AwaitingReview, run.Status);
        Assert.Empty(run.PendingReviews);
        Assert.Empty(await pipeline.Gateway.SentAsync());
    }

    [Theory]
    [InlineData("t-1002", Risky)]
    [InlineData(" T-1002 ", Risky)]
    [InlineData("t-1001", Verified)]
    public async Task A_ticket_id_the_model_typed_its_own_way_is_the_runs_ticket(string typed, string draft)
    {
        // The model names the run's ticket in lower case or with spaces: the reply is evaluated,
        // approved and sent under the ticket id the stores know.
        var ticket = typed.Trim().ToUpperInvariant();
        var pipeline = BuildFor(ticket, typed, draft);

        var run = await pipeline.Runner.StartAsync(new TicketId(ticket), "Where is my order?");

        if (run.Status == ReplyRunStatus.AwaitingReview)
            await pipeline.Runner.ResumeAsync(run, run.PendingReviews[0].CallId, HumanVerdict.Approve("reviewer@test"));

        var sent = Assert.Single(await pipeline.Gateway.SentAsync());
        Assert.Equal((new TicketId(ticket), draft), (sent.Key.TicketId, sent.Text));
    }

    [Fact]
    public async Task A_run_out_of_rounds_says_so_and_sends_nothing()
    {
        // Every draft is empty: the policy blocks each one without asking anyone, and the agent
        // keeps writing until the rounds run out.
        var pipeline = Build("T-1001", [.. Enumerable.Repeat(" ", 6)]);

        var run = await pipeline.Runner.StartAsync(new TicketId("T-1001"), "Where is my order?");

        Assert.Equal(ReplyRunStatus.Completed, run.Status);
        Assert.StartsWith("Stopped after 4 rounds of drafts", run.FinalText, StringComparison.Ordinal);
        Assert.Empty(await pipeline.Gateway.SentAsync());
    }

    [Fact]
    public async Task A_risky_draft_stops_the_run_with_a_pending_review_and_nothing_is_sent()
    {
        var pipeline = Build("T-1002", Risky);

        var run = await pipeline.Runner.StartAsync(new TicketId("T-1002"), "Damaged package.");

        Assert.Equal(ReplyRunStatus.AwaitingReview, run.Status);
        var review = Assert.Single(run.PendingReviews);
        Assert.Equal(Risky, review.Text);
        Assert.Equal("li.wang@example.com", review.Recipient);
        Assert.Equal(PolicyOutcome.NeedsHuman, review.Decision.Outcome);
        Assert.Empty(await pipeline.Gateway.SentAsync());
    }

    [Fact]
    public async Task Resuming_with_an_approval_sends_the_reviewed_text_once()
    {
        var pipeline = Build("T-1002", Risky);
        var run = await pipeline.Runner.StartAsync(new TicketId("T-1002"), "Damaged package.");

        await pipeline.Runner.ResumeAsync(run, run.PendingReviews[0].CallId, HumanVerdict.Approve("reviewer@test"));

        Assert.Equal(ReplyRunStatus.Completed, run.Status);
        Assert.Equal(Risky, Assert.Single(await pipeline.Gateway.SentAsync()).Text);
        Assert.Contains(await pipeline.Audit.EntriesAsync(), e => e.Event == "sent" && e.Actor == "reviewer@test");
    }

    [Fact]
    public async Task Resuming_with_a_rejection_sends_the_rewrite_to_a_human_too()
    {
        var pipeline = Build("T-1002", Risky, Safe);
        var run = await pipeline.Runner.StartAsync(new TicketId("T-1002"), "Damaged package.");

        await pipeline.Runner.ResumeAsync(run, run.PendingReviews[0].CallId, HumanVerdict.Reject("reviewer@test", "No refund promises."));

        Assert.Equal(ReplyRunStatus.AwaitingReview, run.Status);
        var rewrite = Assert.Single(run.PendingReviews);
        Assert.Equal(Safe, rewrite.Text);
        Assert.Equal(PolicyStage.PriorRejection, rewrite.Decision.Stage);
        Assert.Empty(await pipeline.Gateway.SentAsync());
    }

    [Fact]
    public async Task An_edit_sends_the_reviewers_text_and_names_the_reviewer()
    {
        var pipeline = Build("T-1002", Risky);
        var run = await pipeline.Runner.StartAsync(new TicketId("T-1002"), "Damaged package.");

        await pipeline.Runner.ResumeAsync(run, run.PendingReviews[0].CallId, HumanVerdict.Edit("reviewer@test", Safe));

        Assert.Equal(ReplyRunStatus.Completed, run.Status);
        Assert.Equal(Safe, Assert.Single(await pipeline.Gateway.SentAsync()).Text);
        Assert.Contains(await pipeline.Audit.EntriesAsync(), e => e.Event == "human-edited" && e.Actor == "reviewer@test");
        Assert.Contains(await pipeline.Audit.EntriesAsync(), e => e.Event == "sent" && e.Actor == "reviewer@test");
    }

    [Fact]
    public async Task An_edit_that_changes_nothing_counts_as_an_approval()
    {
        var pipeline = Build("T-1002", Risky);
        var run = await pipeline.Runner.StartAsync(new TicketId("T-1002"), "Damaged package.");

        await pipeline.Runner.ResumeAsync(run, run.PendingReviews[0].CallId, HumanVerdict.Edit("reviewer@test", Risky));

        Assert.Equal(ReplyRunStatus.Completed, run.Status);
        Assert.Equal(Risky, Assert.Single(await pipeline.Gateway.SentAsync()).Text);
        var audit = await pipeline.Audit.EntriesAsync();
        Assert.Contains(audit, e => e.Event == "human-approved" && e.Actor == "reviewer@test");
        Assert.DoesNotContain(audit, e => e.Event == "human-edited");
    }

    [Fact]
    public async Task An_edit_that_breaks_the_order_facts_is_refused_and_the_review_stays_pending()
    {
        var pipeline = Build("T-1002", Risky);
        var run = await pipeline.Runner.StartAsync(new TicketId("T-1002"), "Damaged package.");
        var callId = run.PendingReviews[0].CallId;

        var refused = await Assert.ThrowsAsync<EditRefusedException>(() =>
            pipeline.Runner.ResumeAsync(run, callId, HumanVerdict.Edit("reviewer@test", "Your order #A-9999 was delivered on November 7.")));

        Assert.Equal($"Runs.EditRefused.{PolicyStage.Facts}", refused.Error.Code);
        Assert.Equal(ReplyRunStatus.AwaitingReview, run.Status);
        Assert.Equal(callId, Assert.Single(run.PendingReviews).CallId);
        Assert.Empty(await pipeline.Gateway.SentAsync());
    }

    [Fact]
    public async Task A_verified_reply_completes_without_stopping()
    {
        var pipeline = Build("T-1001", Verified);

        var run = await pipeline.Runner.StartAsync(new TicketId("T-1001"), "Where is my order?");

        Assert.Equal(ReplyRunStatus.Completed, run.Status);
        Assert.Empty(run.PendingReviews);
        Assert.Equal(Verified, Assert.Single(await pipeline.Gateway.SentAsync()).Text);
    }

    [Fact]
    public async Task An_unknown_review_cannot_be_answered()
    {
        var pipeline = Build("T-1002", Risky);
        var run = await pipeline.Runner.StartAsync(new TicketId("T-1002"), "Damaged package.");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            pipeline.Runner.ResumeAsync(run, "not-a-call", HumanVerdict.Approve("reviewer@test")));
        Assert.Empty(await pipeline.Gateway.SentAsync());
    }

    [Fact]
    public async Task A_completed_run_cannot_be_resumed()
    {
        var pipeline = Build("T-1002", Risky);
        var run = await pipeline.Runner.StartAsync(new TicketId("T-1002"), "Damaged package.");
        var callId = run.PendingReviews[0].CallId;
        await pipeline.Runner.ResumeAsync(run, callId, HumanVerdict.Approve("reviewer@test"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            pipeline.Runner.ResumeAsync(run, callId, HumanVerdict.Approve("reviewer@test")));
        Assert.Single(await pipeline.Gateway.SentAsync());
    }
}
