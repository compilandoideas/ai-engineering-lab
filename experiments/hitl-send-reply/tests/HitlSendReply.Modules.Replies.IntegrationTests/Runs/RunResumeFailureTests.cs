using HitlSendReply.Modules.Replies.Application.Abstractions.Agent;
using HitlSendReply.Modules.Replies.Application.Runs.ReviewRun;
using HitlSendReply.Modules.Replies.Application.Services;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Llm;
using HitlSendReply.Modules.Replies.Infrastructure.Repositories;
using HitlSendReply.Modules.Replies.Infrastructure.Runs;
using HitlSendReply.Modules.Replies.Infrastructure.Scripted;
using HitlSendReply.Modules.Replies.Infrastructure.Sessions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace HitlSendReply.Modules.Replies.IntegrationTests.Runs;

/// <summary>
/// The agent can break after a person's verdict was taken: its model fails, or the run has spent
/// its budget. The run then ends as failed instead of waiting for ever on a review nobody can take
/// again, and a reply that had already left is recorded and announced.
/// </summary>
public sealed class RunResumeFailureTests
{
    private const string Risky = "This was our mistake, we will refund you.";
    private static readonly TicketId Ticket = new("T-1002");

    private readonly InMemoryRunRepository _runs = new();
    private readonly InMemoryActiveRuns _active = new();

    private ReviewRunCommandHandler Handler() => new(_runs, _active, NullLogger<ReviewRunCommandHandler>.Instance);

    // A run waiting for a person on one risky draft. The model is allowed that one call: the call
    // that follows the review is refused.
    private async Task<(Run Run, ActiveRun Active)> AwaitingReviewAsync()
    {
        var meter = new ModelUsageMeter(new ModelBudget(MaxCalls: 1, MaxTokens: 0));
        var model = new MeteredChatClient(new ScriptedChatClient(Ticket.Value, [Risky]), "agent", "small-model", meter);
        var judge = new ScriptedJudge(_ => JudgeSignal.EscalateFor(JudgeCategory.Commitment, "Promises a refund."));
        var pipeline = Pipeline.Create(model, judge, human: null, ticketId: Ticket);
        var active = new ActiveRun(pipeline.Session(RunMode.Live, usage: meter));
        var run = Run.Start(pipeline.RunId, Ticket, "The package arrived damaged.", RunMode.Live);
        await _runs.AddAsync(run);
        _active.Add(run.Id, active);

        active.StartInBackground(run, () => active.Session.Agent.StartAsync(Ticket, "The package arrived damaged."), _ => { }, _ => Task.CompletedTask);
        await active.Started;

        Assert.Equal(RunStatus.AwaitingReview, run.Status);
        return (run, active);
    }

    [Fact]
    public async Task An_agent_that_breaks_after_an_approval_fails_the_run_and_the_approved_reply_still_leaves()
    {
        var (run, _) = await AwaitingReviewAsync();
        var callId = run.PendingReviews[0].CallId;

        var reviewed = await Handler().Handle(new ReviewRunCommand(run.Id, callId, true, null, null, "camila.rojas@example.com"), CancellationToken.None);

        Assert.Equal("Runs.ResumeFailed", reviewed.Error.Code);
        Assert.Equal(RunStatus.Failed, run.Status);
        Assert.Contains("limit of 1 calls", run.Error);
        Assert.Empty(run.PendingReviews);
        Assert.Equal(Risky, Assert.Single(run.Sent).Text);
        Assert.IsType<ReplySentDomainEvent>(Assert.Single(run.DomainEvents));
    }

    [Fact]
    public async Task An_agent_that_breaks_after_a_rejection_fails_the_run_and_sends_nothing()
    {
        var (run, active) = await AwaitingReviewAsync();
        var callId = run.PendingReviews[0].CallId;

        var reviewed = await Handler().Handle(new ReviewRunCommand(run.Id, callId, false, "Do not promise a refund.", null, "reviewer"), CancellationToken.None);

        Assert.Equal("Runs.ResumeFailed", reviewed.Error.Code);
        Assert.Equal(RunStatus.Failed, run.Status);
        Assert.Empty(run.Sent);
        Assert.Empty(await active.Session.Gateway.SentAsync());
    }

    [Theory]
    [InlineData(typeof(HttpRequestException), RunFailure.Unreachable)]
    [InlineData(typeof(TaskCanceledException), RunFailure.TimedOut)]
    [InlineData(typeof(InvalidOperationException), RunFailure.Unknown)]
    public void What_the_provider_or_the_database_said_never_reaches_the_run(Type kind, string shown)
    {
        var failure = (Exception)Activator.CreateInstance(kind, "401 from https://llm.internal:8443/v1 with key sk-live-123")!;

        Assert.Equal(shown, RunFailure.Describe(failure));
        Assert.Equal("The run reached its limit.", RunFailure.Describe(new ModelBudgetExceededException("The run reached its limit.")));
    }

    [Fact]
    public async Task A_run_that_failed_while_it_continued_takes_no_second_review()
    {
        var (run, _) = await AwaitingReviewAsync();
        var callId = run.PendingReviews[0].CallId;
        var handler = Handler();
        await handler.Handle(new ReviewRunCommand(run.Id, callId, true, null, null, "reviewer"), CancellationToken.None);

        var again = await handler.Handle(new ReviewRunCommand(run.Id, callId, true, null, null, "reviewer"), CancellationToken.None);

        Assert.Equal("Runs.Starting", again.Error.Code);
        Assert.Single(run.Sent);
    }

    [Fact]
    public async Task A_reviewer_who_leaves_while_the_agent_continues_does_not_stop_it()
    {
        // No budget here: the agent can finish. The request is cancelled once the gate is taken.
        var model = new ScriptedChatClient(Ticket.Value, [Risky]);
        var judge = new ScriptedJudge(_ => JudgeSignal.EscalateFor(JudgeCategory.Commitment, "Promises a refund."));
        var pipeline = Pipeline.Create(model, judge, human: null, ticketId: Ticket);
        var active = new ActiveRun(pipeline.Session(RunMode.Scenario));
        var run = Run.Start(pipeline.RunId, Ticket, "The package arrived damaged.", RunMode.Scenario);
        await _runs.AddAsync(run);
        _active.Add(run.Id, active);
        active.StartInBackground(run, () => active.Session.Agent.StartAsync(Ticket, "The package arrived damaged."), _ => { }, _ => Task.CompletedTask);
        await active.Started;
        using var leaving = new CancellationTokenSource();
        var runs = new CancelOnFind(_runs, leaving);

        var reviewed = await new ReviewRunCommandHandler(runs, _active, NullLogger<ReviewRunCommandHandler>.Instance)
            .Handle(new ReviewRunCommand(run.Id, run.PendingReviews[0].CallId, true, null, null, "reviewer"), leaving.Token);

        Assert.True(reviewed.IsSuccess);
        Assert.Equal(RunStatus.Completed, run.Status);
        Assert.Equal(Risky, Assert.Single(run.Sent).Text);
    }

    [Fact]
    public async Task A_run_that_cannot_be_saved_when_it_starts_is_saved_again()
    {
        var pipeline = Pipeline.Create(new ScriptedChatClient(Ticket.Value, [Risky]), ScriptedJudge.AlwaysClear(), human: null, ticketId: Ticket);
        var active = new ActiveRun(pipeline.Session(RunMode.Scenario), settleRetryPause: TimeSpan.FromMilliseconds(1));
        var run = Run.Start(pipeline.RunId, Ticket, "The package arrived damaged.", RunMode.Scenario);
        var saves = 0;

        active.StartInBackground(
            run,
            () => active.Session.Agent.StartAsync(Ticket, "The package arrived damaged."),
            _ => { },
            _ => ++saves < ActiveRun.SettleAttempts ? throw new TimeoutException("The database did not answer.") : Task.CompletedTask);
        await active.Started;

        Assert.Equal(ActiveRun.SettleAttempts, saves);
    }

    // The second read is the one under the gate: the reviewer's request is cancelled right there.
    private sealed class CancelOnFind(InMemoryRunRepository inner, CancellationTokenSource leaving)
        : Domain.Abstractions.Repositories.IRunRepository
    {
        private int _finds;

        public async Task<Run?> FindAsync(RunId runId, CancellationToken cancellationToken = default)
        {
            var run = await inner.FindAsync(runId, cancellationToken);

            if (++_finds == 2)
                await leaving.CancelAsync();

            return run;
        }

        public Task<IReadOnlyList<Run>> ListForTicketAsync(TicketId ticketId, Language language, CancellationToken cancellationToken = default) =>
            inner.ListForTicketAsync(ticketId, language, cancellationToken);

        public Task AddAsync(Run run, CancellationToken cancellationToken = default) => inner.AddAsync(run, cancellationToken);

        public Task UpdateAsync(Run run, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return inner.UpdateAsync(run, cancellationToken);
        }
    }
}
