using System.ClientModel;
using HitlSendReply.Modules.Replies.Application.Abstractions.Judge;
using HitlSendReply.Modules.Replies.Infrastructure.Judge;
using Microsoft.Extensions.AI;
using OpenAI;

namespace HitlSendReply.Modules.Replies.Infrastructure.Llm;

/// <summary>
/// Any OpenAI-compatible endpoint: OpenAI, Azure OpenAI (v1 endpoint) or Ollama
/// (LAB_LLM_ENDPOINT=http://localhost:11434/v1, any non-empty key).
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

    public static LlmSettings? FromEnvironment()
    {
        var key = Env("LAB_LLM_API_KEY") ?? Env("OPENAI_API_KEY");
        if (key is null)
        {
            return null;
        }

        // LAB_LLM_MODEL (older single setting) applies to both unless a specific one is set.
        var shared = Env("LAB_LLM_MODEL");
        var endpoint = Env("LAB_LLM_ENDPOINT");
        return new LlmSettings(
            endpoint is null ? null : new Uri(endpoint),
            key,
            Env("LAB_AGENT_MODEL") ?? shared ?? DefaultAgentModel,
            Env("LAB_JUDGE_MODEL") ?? shared ?? DefaultJudgeModel,
            Env("LAB_JUDGE")?.ToLowerInvariant() == "rubric" ? "rubric" : "simple");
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

    /// <summary>LAB_JUDGE=rubric selects <see cref="RubricReplyJudge"/>; anything else the simple judge.</summary>
    public IReplyJudge CreateJudge(IChatClient judgeModel) =>
        JudgeKind == "rubric" ? new RubricReplyJudge(judgeModel) : new LlmReplyJudge(judgeModel);

    private static string? Env(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } v && !string.IsNullOrWhiteSpace(v) ? v : null;

    public const string MissingMessage = """
        No LLM configured. Set:
          OPENAI_API_KEY    API key (or LAB_LLM_API_KEY; any non-empty value for Ollama)
          LAB_AGENT_MODEL   optional; default gpt-4.1-mini-2025-04-14
          LAB_JUDGE_MODEL   optional; default gpt-4.1-2025-04-14
          LAB_JUDGE         optional; simple (default) or rubric
          LAB_LLM_ENDPOINT  optional; e.g. http://localhost:11434/v1 for Ollama
        """;
}
