using System.ClientModel;
using System.ClientModel.Primitives;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Infrastructure.Agent;
using HitlSendReply.Modules.Replies.Infrastructure.Judge;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Judge;
using Microsoft.Extensions.AI;
using OpenAI;

namespace HitlSendReply.Modules.Replies.Infrastructure.Llm;

/// <summary>
/// Any OpenAI-compatible endpoint: OpenAI, Azure OpenAI (v1 endpoint) or Ollama
/// (Llm:Endpoint=http://localhost:11434/v1, any non-empty key). Built from <see cref="LlmOptions"/>.
/// The agent and the judge use separate models: drafting is cheap, judging is where errors cost.
/// </summary>
public sealed record LlmSettings(
    Uri? Endpoint,
    string ApiKey,
    string AgentModel,
    string JudgeModel,
    string JudgeKind = "simple",
    int TimeoutSeconds = LlmSettings.DefaultTimeoutSeconds,
    int MaxRetries = LlmSettings.DefaultMaxRetries,
    int MaxCallsPerRun = LlmSettings.DefaultMaxCallsPerRun,
    long MaxTokensPerRun = LlmSettings.DefaultMaxTokensPerRun)
{
    /// <summary>A reply is a few short calls: one that takes longer than this is not coming.</summary>
    public const int DefaultTimeoutSeconds = 30;

    /// <summary>Two more tries with the client's backoff; after that the run fails or the judge fails closed.</summary>
    public const int DefaultMaxRetries = 2;

    /// <summary>A normal run makes three to six calls; twelve leaves room for a rejected draft and stops a loop.</summary>
    public const int DefaultMaxCallsPerRun = 12;

    public const long DefaultMaxTokensPerRun = 60_000;

    /// <summary>What one run may spend.</summary>
    public ModelBudget Budget => new(MaxCallsPerRun, MaxTokensPerRun);

    public const string DefaultAgentModel = "gpt-4.1-mini-2025-04-14";

    /// <summary>
    /// gpt-4.1 by default: in the 100-draft judge study it was stable on 90/90 Spanish drafts with
    /// no escapes, where gpt-4.1-mini missed 4 vague/evasive drafts in every run.
    /// Pinned to a snapshot, not the alias: the eval baseline (tests/HitlSendReply.Modules.Replies.Evals/baseline.json) is only valid for this exact model.
    /// </summary>
    public const string DefaultJudgeModel = "gpt-4.1-2025-04-14";

    /// <summary>
    /// The settings to use, or null when no key is configured. <paramref name="fallbackApiKey"/> is
    /// OPENAI_API_KEY, the name most tools and CI secrets use, read when Llm:ApiKey is empty.
    /// </summary>
    public static LlmSettings? From(LlmOptions options, string? fallbackApiKey = null)
    {
        var key = NonEmpty(options.ApiKey) ?? NonEmpty(fallbackApiKey);

        if (key is null)
            return null;

        var endpoint = NonEmpty(options.Endpoint);
        return new LlmSettings(
            endpoint is null ? null : new Uri(endpoint),
            key,
            NonEmpty(options.AgentModel) ?? DefaultAgentModel,
            NonEmpty(options.JudgeModel) ?? DefaultJudgeModel,
            string.Equals(options.Judge, "rubric", StringComparison.OrdinalIgnoreCase) ? "rubric" : "simple",
            options.TimeoutSeconds > 0 ? options.TimeoutSeconds : DefaultTimeoutSeconds,
            Math.Max(options.MaxRetries, 0),
            Math.Max(options.MaxCallsPerRun, 0),
            Math.Max(options.MaxTokensPerRun, 0));
    }

    public IChatClient CreateChatClient(string model) =>
        new OpenAIClient(new ApiKeyCredential(ApiKey), ClientOptions()).GetChatClient(model).AsIChatClient();

    /// <summary>
    /// How the provider is called: a time limit per call and a set number of new tries, said here
    /// instead of left to the client's defaults. The client waits longer between each try and
    /// honors the provider's Retry-After.
    /// </summary>
    internal OpenAIClientOptions ClientOptions()
    {
        var options = new OpenAIClientOptions
        {
            NetworkTimeout = TimeSpan.FromSeconds(TimeoutSeconds),
            RetryPolicy = new ClientRetryPolicy(MaxRetries),
        };

        if (Endpoint is not null)
            options.Endpoint = Endpoint;

        return options;
    }

    /// <summary>Llm:Judge=rubric selects <see cref="RubricReplyJudge"/>; anything else the simple judge.</summary>
    public IReplyJudge CreateJudge(IChatClient judgeModel) =>
        JudgeKind == "rubric" ? new RubricReplyJudge(judgeModel) : new LlmReplyJudge(judgeModel);

    /// <summary>What a run records about who answered: both models and the instructions in use.</summary>
    public RunProvenance Provenance =>
        new(
            AgentModel,
            JudgeModel,
            PromptVersion.Of(
                SupportAgent.Instructions,
                JudgeKind == "rubric" ? RubricReplyJudge.Instructions : LlmReplyJudge.Instructions));

    private static string? NonEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    public const string MissingMessage = """
        No LLM configured. Store the key once in the AppHost's user secrets:
          dotnet user-secrets set "Parameters:openai-api-key" "sk-..." --project HitlSendReply.AppHost
        or set it in the environment: Llm__ApiKey (or OPENAI_API_KEY).
        Optional: Llm__AgentModel, Llm__JudgeModel, Llm__Judge (simple or rubric), Llm__Endpoint (e.g. Ollama).
        """;
}
