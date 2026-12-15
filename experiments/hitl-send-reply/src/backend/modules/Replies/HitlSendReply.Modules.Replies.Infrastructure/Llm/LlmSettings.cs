using System.ClientModel;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Services;
using HitlSendReply.Modules.Replies.Infrastructure.Services;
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
    string JudgeKind = "simple")
{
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
        {
            return null;
        }

        var endpoint = NonEmpty(options.Endpoint);
        return new LlmSettings(
            endpoint is null ? null : new Uri(endpoint),
            key,
            NonEmpty(options.AgentModel) ?? DefaultAgentModel,
            NonEmpty(options.JudgeModel) ?? DefaultJudgeModel,
            string.Equals(options.Judge, "rubric", StringComparison.OrdinalIgnoreCase) ? "rubric" : "simple");
    }

    public IChatClient CreateChatClient(string model)
    {
        var options = new OpenAIClientOptions();
        if (Endpoint is not null)
        {
            options.Endpoint = Endpoint;
        }

        return new OpenAIClient(new ApiKeyCredential(ApiKey), options).GetChatClient(model).AsIChatClient();
    }

    /// <summary>Llm:Judge=rubric selects <see cref="RubricReplyJudge"/>; anything else the simple judge.</summary>
    public IReplyJudge CreateJudge(IChatClient judgeModel) =>
        JudgeKind == "rubric" ? new RubricReplyJudge(judgeModel) : new LlmReplyJudge(judgeModel);

    private static string? NonEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    public const string MissingMessage = """
        No LLM configured. Store the key once in the AppHost's user secrets:
          dotnet user-secrets set "Parameters:openai-api-key" "sk-..." --project HitlSendReply.AppHost
        or set it in the environment: Llm__ApiKey (or OPENAI_API_KEY).
        Optional: Llm__AgentModel, Llm__JudgeModel, Llm__Judge (simple or rubric), Llm__Endpoint (e.g. Ollama).
        """;
}
