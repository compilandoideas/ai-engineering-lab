namespace HitlSendReply.Modules.Replies.Infrastructure.Llm;

/// <summary>
/// The "Llm" configuration section: appsettings, user secrets, environment variables (Llm__ApiKey,
/// Llm__AgentModel...) or a vault, whatever the host loads. Under Aspire the AppHost passes the key from
/// its secret parameter "openai-api-key". OPENAI_API_KEY is still read when Llm:ApiKey is empty.
/// </summary>
public sealed class LlmOptions
{
    public const string SectionName = "Llm";

    /// <summary>Any non-empty value for Ollama. Empty: no live model, scenarios only.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Empty for OpenAI; for example http://localhost:11434/v1 for Ollama.</summary>
    public string? Endpoint { get; set; }

    public string AgentModel { get; set; } = LlmSettings.DefaultAgentModel;

    public string JudgeModel { get; set; } = LlmSettings.DefaultJudgeModel;

    /// <summary>simple (default) or rubric.</summary>
    public string Judge { get; set; } = "simple";

    /// <summary>How long one call to a model may take before it is given up.</summary>
    public int TimeoutSeconds { get; set; } = LlmSettings.DefaultTimeoutSeconds;

    /// <summary>How many times a call that failed for a passing reason (429, 5xx, network) is tried again.</summary>
    public int MaxRetries { get; set; } = LlmSettings.DefaultMaxRetries;

    /// <summary>The most calls one run may make to the models, agent and judge together. Zero: no limit.</summary>
    public int MaxCallsPerRun { get; set; } = LlmSettings.DefaultMaxCallsPerRun;

    /// <summary>The most tokens one run may use, sent and received together. Zero: no limit.</summary>
    public long MaxTokensPerRun { get; set; } = LlmSettings.DefaultMaxTokensPerRun;
}
