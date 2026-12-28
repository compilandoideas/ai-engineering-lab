using HitlSendReply.Modules.Replies.Domain.Tickets;
using System.Diagnostics;
using HitlSendReply.Modules.Replies.Application.Abstractions.Sessions;
using HitlSendReply.Modules.Replies.Application.Services;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Infrastructure.Llm;
using Microsoft.Extensions.AI;
using Xunit;

namespace HitlSendReply.Modules.Replies.UnitTests.Llm;

/// <summary>
/// Every call to a model is counted on its run's meter (calls, tokens, time) and is a span that
/// names the model and its role, never the prompt or the answer.
/// </summary>
public class MeteredChatClientTests
{
    private sealed class FakeModel(Func<ChatResponse> answer) : IChatClient
    {
        public bool Disposed { get; private set; }

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(answer());

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            await Task.Yield();
            yield return new ChatResponseUpdate(ChatRole.Assistant, "Your order ");
            yield return new ChatResponseUpdate(ChatRole.Assistant, "shipped.");
            yield return new ChatResponseUpdate(ChatRole.Assistant, [new UsageContent(new UsageDetails { InputTokenCount = 40, OutputTokenCount = 6 })]);
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose() => Disposed = true;
    }

    private static ChatResponse Answer(long input, long output) =>
        new(new ChatMessage(ChatRole.Assistant, "Your order shipped."))
        {
            Usage = new UsageDetails { InputTokenCount = input, OutputTokenCount = output },
        };

    private static readonly ChatMessage[] Question = [new(ChatRole.User, "Where is my order? I am Ana Perez.")];

    [Fact]
    public async Task Each_call_adds_its_tokens_to_the_run_whoever_made_it()
    {
        var meter = new ModelUsageMeter();
        var agent = new MeteredChatClient(new FakeModel(() => Answer(120, 30)), "agent", "small-model", meter);
        var judge = new MeteredChatClient(new FakeModel(() => Answer(200, 5)), "judge", "big-model", meter);

        await agent.GetResponseAsync(Question);
        await agent.GetResponseAsync(Question);
        await judge.GetResponseAsync(Question);

        var usage = meter.Snapshot();
        Assert.Equal((3, 440L, 65L), (usage.Calls, usage.InputTokens, usage.OutputTokens));
    }

    [Fact]
    public async Task A_streamed_answer_is_counted_from_the_usage_it_reports_at_the_end()
    {
        var meter = new ModelUsageMeter();
        var agent = new MeteredChatClient(new FakeModel(() => Answer(0, 0)), "agent", "small-model", meter);
        var text = "";

        await foreach (var update in agent.GetStreamingResponseAsync(Question))
            text += update.Text;

        var usage = meter.Snapshot();
        Assert.Equal("Your order shipped.", text);
        Assert.Equal((1, 40L, 6L), (usage.Calls, usage.InputTokens, usage.OutputTokens));
    }

    [Fact]
    public async Task A_model_that_reports_no_tokens_or_fails_still_counts_as_a_call()
    {
        var meter = new ModelUsageMeter();
        var silent = new MeteredChatClient(new FakeModel(() => new ChatResponse(new ChatMessage(ChatRole.Assistant, "ok"))), "agent", "local-model", meter);
        var broken = new MeteredChatClient(new FakeModel(() => throw new TimeoutException("no answer")), "judge", "big-model", meter);

        await silent.GetResponseAsync(Question);
        await Assert.ThrowsAsync<TimeoutException>(() => broken.GetResponseAsync(Question));

        var usage = meter.Snapshot();
        Assert.Equal((2, 0L, 0L), (usage.Calls, usage.InputTokens, usage.OutputTokens));
    }

    [Fact]
    public async Task The_span_names_the_model_and_its_role_and_carries_no_text_of_the_conversation()
    {
        var spans = new List<Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == MeteredChatClient.SourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = activity =>
            {
                if (activity.OperationName == "chat span-test-model")
                    lock (spans)
                        spans.Add(activity);
            },
        };
        ActivitySource.AddActivityListener(listener);
        var judge = new MeteredChatClient(new FakeModel(() => Answer(200, 5)), "judge", "span-test-model", new ModelUsageMeter());

        await judge.GetResponseAsync(Question);

        var span = Assert.Single(spans);
        Assert.Equal("judge", span.GetTagItem("hitl.model.role"));
        Assert.Equal("span-test-model", span.GetTagItem("gen_ai.request.model"));
        Assert.Equal(200L, span.GetTagItem("gen_ai.usage.input_tokens"));
        Assert.Equal(5L, span.GetTagItem("gen_ai.usage.output_tokens"));
        Assert.DoesNotContain(span.TagObjects, tag => tag.Value is string text
            && (text.Contains("Ana", StringComparison.Ordinal) || text.Contains("shipped", StringComparison.Ordinal)));
    }

    [Fact]
    public void Disposing_the_run_s_wrapper_leaves_the_shared_model_alone()
    {
        var shared = new FakeModel(() => Answer(1, 1));

        new MeteredChatClient(shared, "agent", "small-model", new ModelUsageMeter()).Dispose();

        Assert.False(shared.Disposed);
    }

    [Fact]
    public async Task What_the_session_counted_is_copied_onto_the_run_and_never_goes_down()
    {
        var meter = new ModelUsageMeter();
        meter.Add(120, 30, TimeSpan.FromMilliseconds(800));
        var session = new RunSession(new RunId("run-1"), agent: null!, gateway: null!, audit: null!, RunMode.Live, usage: meter);
        var run = Run.Start(new RunId("run-1"), new TicketId("T-1001"), "Where is my order?", RunMode.Live);

        await new ActiveRun(session).SyncAsync(run);
        run.RecordUsage(ModelUsage.None);

        Assert.Equal(new ModelUsage(1, 120, 30, 800), run.Usage);
    }
}
