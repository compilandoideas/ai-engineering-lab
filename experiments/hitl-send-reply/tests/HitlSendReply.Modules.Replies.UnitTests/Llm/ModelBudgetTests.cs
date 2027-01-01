using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Services;
using HitlSendReply.Modules.Replies.Infrastructure.Gateway;
using HitlSendReply.Modules.Replies.Infrastructure.Repositories;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Judge;
using HitlSendReply.Modules.Replies.Infrastructure.Llm;
using Microsoft.Extensions.AI;
using Xunit;

namespace HitlSendReply.Modules.Replies.UnitTests.Llm;

/// <summary>
/// A run may ask the models only so much. Past its budget the call is refused before the provider
/// is reached, and the provider is called with a time limit and a set number of new tries.
/// </summary>
public sealed class ModelBudgetTests
{
    private sealed class CountingModel : IChatClient
    {
        public int Calls { get; private set; }

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            Calls++;

            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "ok"))
            {
                Usage = new UsageDetails { InputTokenCount = 400, OutputTokenCount = 100 },
            });
        }

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            Calls++;
            await Task.Yield();
            yield return new ChatResponseUpdate(ChatRole.Assistant, "ok");
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }

    private static readonly ChatMessage[] Question = [new(ChatRole.User, "Where is my order?")];

    [Fact]
    public async Task A_run_that_made_its_calls_gets_no_other_and_the_provider_is_not_reached()
    {
        var model = new CountingModel();
        var client = new MeteredChatClient(model, "agent", "small-model", new ModelUsageMeter(new ModelBudget(MaxCalls: 2, MaxTokens: 0)));

        await client.GetResponseAsync(Question);
        await client.GetResponseAsync(Question);

        var refused = await Assert.ThrowsAsync<ModelBudgetExceededException>(() => client.GetResponseAsync(Question));
        Assert.Contains("2 calls", refused.Message);
        Assert.Equal(2, model.Calls);
    }

    [Fact]
    public async Task A_run_that_used_its_tokens_gets_no_other_call()
    {
        var model = new CountingModel();
        var client = new MeteredChatClient(model, "agent", "small-model", new ModelUsageMeter(new ModelBudget(MaxCalls: 0, MaxTokens: 900)));

        await client.GetResponseAsync(Question);
        await client.GetResponseAsync(Question);

        await Assert.ThrowsAsync<ModelBudgetExceededException>(() => client.GetResponseAsync(Question));
        Assert.Equal(2, model.Calls);
    }

    [Fact]
    public async Task A_streamed_call_is_refused_the_same_way()
    {
        var model = new CountingModel();
        var client = new MeteredChatClient(model, "agent", "small-model", new ModelUsageMeter(new ModelBudget(MaxCalls: 1, MaxTokens: 0)));

        await client.GetResponseAsync(Question);

        await Assert.ThrowsAsync<ModelBudgetExceededException>(async () =>
        {
            await foreach (var _ in client.GetStreamingResponseAsync(Question))
            {
            }
        });
        Assert.Equal(1, model.Calls);
    }

    [Fact]
    public async Task The_agent_and_the_judge_spend_from_the_same_budget()
    {
        var meter = new ModelUsageMeter(new ModelBudget(MaxCalls: 1, MaxTokens: 0));
        var agent = new MeteredChatClient(new CountingModel(), "agent", "small-model", meter);
        var judge = new MeteredChatClient(new CountingModel(), "judge", "big-model", meter);

        await agent.GetResponseAsync(Question);

        await Assert.ThrowsAsync<ModelBudgetExceededException>(() => judge.GetResponseAsync(Question));
    }

    [Fact]
    public async Task With_no_budget_nothing_is_refused()
    {
        var model = new CountingModel();
        var client = new MeteredChatClient(model, "agent", "small-model", new ModelUsageMeter());

        for (var call = 0; call < 50; call++)
            await client.GetResponseAsync(Question);

        Assert.Equal(50, model.Calls);
    }

    [Fact]
    public async Task A_judge_out_of_budget_cannot_be_asked_so_the_policy_sends_the_draft_to_a_person()
    {
        var spent = new ModelUsageMeter(new ModelBudget(MaxCalls: 1, MaxTokens: 0));
        spent.Add(10, 10, TimeSpan.Zero);
        var judge = new LlmReplyJudge(new MeteredChatClient(new CountingModel(), "judge", "big-model", spent));
        var policy = new PublishPolicy(
            SampleTickets.Store(Language.En),
            AgentPermissions.EmailOnly("SupportAgent"),
            new InMemoryReplyGateway(TimeProvider.System),
            judge,
            new PublishPolicyOptions("SupportAgent", TimeSpan.FromSeconds(5)));

        var decision = await policy.EvaluateAsync(
            ProposedReply.Create(new TicketId("T-1001"), "According to our system, your order #A-1042 shipped on November 12."));

        Assert.Equal(PolicyOutcome.NeedsHuman, decision.Outcome);
        Assert.Equal(PolicyStage.Error, decision.Stage);
        Assert.Contains(nameof(ModelBudgetExceededException), decision.Reason);
    }

    [Fact]
    public void The_provider_is_called_with_the_time_limit_and_the_tries_of_the_configuration()
    {
        var settings = LlmSettings.From(new LlmOptions { ApiKey = "key", TimeoutSeconds = 12, MaxRetries = 1, MaxCallsPerRun = 5, MaxTokensPerRun = 2000 })!;

        Assert.Equal(TimeSpan.FromSeconds(12), settings.ClientOptions().NetworkTimeout);
        Assert.NotNull(settings.ClientOptions().RetryPolicy);
        Assert.Equal(1, settings.MaxRetries);
        Assert.Equal(new ModelBudget(5, 2000), settings.Budget);
    }

    [Fact]
    public void The_defaults_limit_a_run_and_a_call_without_any_configuration()
    {
        var settings = LlmSettings.From(new LlmOptions { ApiKey = "key" })!;

        Assert.Equal(TimeSpan.FromSeconds(LlmSettings.DefaultTimeoutSeconds), settings.ClientOptions().NetworkTimeout);
        Assert.Equal(new ModelBudget(LlmSettings.DefaultMaxCallsPerRun, LlmSettings.DefaultMaxTokensPerRun), settings.Budget);
    }

    [Fact]
    public void A_time_limit_of_zero_falls_back_to_the_default_instead_of_no_wait_at_all()
    {
        var settings = LlmSettings.From(new LlmOptions { ApiKey = "key", TimeoutSeconds = 0, MaxRetries = -3 })!;

        Assert.Equal(LlmSettings.DefaultTimeoutSeconds, settings.TimeoutSeconds);
        Assert.Equal(0, settings.MaxRetries);
    }
}
