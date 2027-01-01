using HitlSendReply.Modules.Replies.Application.Services;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Llm;
using HitlSendReply.Modules.Replies.Infrastructure.Scripted;
using HitlSendReply.Modules.Replies.Infrastructure.Sessions;
using Xunit;

namespace HitlSendReply.Modules.Replies.IntegrationTests.Runs;

/// <summary>
/// A run that spent its budget stops: the agent is refused its next call, the run ends as failed
/// with the reason where the inbox shows it, and nothing reaches the customer.
/// </summary>
public sealed class RunBudgetTests
{
    [Fact]
    public async Task An_agent_out_of_budget_ends_the_run_as_failed_and_sends_nothing()
    {
        // The run already made the one call it was allowed: the agent's next one is refused.
        var meter = new ModelUsageMeter(new ModelBudget(MaxCalls: 1, MaxTokens: 0));
        meter.Add(300, 40, TimeSpan.FromMilliseconds(500));
        var draft = "According to our system, your order #A-1042 shipped on November 12.";
        var model = new MeteredChatClient(new ScriptedChatClient("T-1001", [draft]), "agent", "small-model", meter);
        var pipeline = Pipeline.Create(model, ScriptedJudge.AlwaysClear(), human: null, ticketId: new TicketId("T-1001"));
        var active = new ActiveRun(pipeline.Session(RunMode.Live, usage: meter));
        var run = Run.Start(pipeline.RunId, new TicketId("T-1001"), "Where is my order?", RunMode.Live);
        Exception? failure = null;

        active.StartInBackground(
            run,
            () => active.Session.Agent.StartAsync(new TicketId("T-1001"), "Where is my order?"),
            exception => failure = exception,
            _ => Task.CompletedTask);
        await active.Started;

        Assert.Equal(RunStatus.Failed, run.Status);
        Assert.Contains("limit of 1 calls", run.Error);
        Assert.IsType<ModelBudgetExceededException>(failure);
        Assert.Empty(await pipeline.Gateway.SentAsync());
        Assert.Equal(1, run.Usage.Calls);
    }

    [Fact]
    public async Task A_reply_sent_before_the_agent_broke_is_still_recorded_and_announced()
    {
        // One call: the draft is verified and sent on its own, then the agent's closing call is refused.
        var meter = new ModelUsageMeter(new ModelBudget(MaxCalls: 1, MaxTokens: 0));
        var draft = "According to our system, your order #A-1042 shipped on November 12.";
        var model = new MeteredChatClient(new ScriptedChatClient("T-1001", [draft]), "agent", "small-model", meter);
        var pipeline = Pipeline.Create(model, ScriptedJudge.AlwaysClear(), human: null, ticketId: new TicketId("T-1001"));
        var active = new ActiveRun(pipeline.Session(RunMode.Live, usage: meter));
        var run = Run.Start(pipeline.RunId, new TicketId("T-1001"), "Where is my order?", RunMode.Live);

        active.StartInBackground(
            run,
            () => active.Session.Agent.StartAsync(new TicketId("T-1001"), "Where is my order?"),
            _ => { },
            _ => Task.CompletedTask);
        await active.Started;

        Assert.Equal(RunStatus.Failed, run.Status);
        Assert.Equal(draft, Assert.Single(run.Sent).Text);
        Assert.IsType<ReplySentDomainEvent>(Assert.Single(run.DomainEvents));
    }
}
