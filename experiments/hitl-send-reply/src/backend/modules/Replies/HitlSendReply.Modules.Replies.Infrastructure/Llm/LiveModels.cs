using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Judge;
using HitlSendReply.Modules.Replies.Domain.Runs;
using Microsoft.Extensions.AI;

namespace HitlSendReply.Modules.Replies.Infrastructure.Llm;

/// <summary>
/// The real agent and judge models, created once per process. Null settings mean no key is
/// configured: live runs are refused with 409 and scenarios still work.
/// </summary>
public sealed class LiveModels(LlmSettings? settings) : IDisposable
{
    private readonly Lazy<IChatClient>? _agent = settings is null ? null : new(() => settings!.CreateChatClient(settings.AgentModel));
    private readonly Lazy<IChatClient>? _judge = settings is null ? null : new(() => settings!.CreateChatClient(settings.JudgeModel));

    public bool IsConfigured => settings is not null;

    /// <summary>Which models answer and the fingerprint of their instructions; none without a key.</summary>
    public RunProvenance Provenance => settings?.Provenance ?? RunProvenance.None;

    public IChatClient Agent => (_agent ?? throw new InvalidOperationException(LlmSettings.MissingMessage)).Value;

    public IReplyJudge CreateJudge() => settings!.CreateJudge((_judge ?? throw new InvalidOperationException(LlmSettings.MissingMessage)).Value);

    /// <summary>A meter for one run, with the budget the configuration gives each run.</summary>
    public ModelUsageMeter NewMeter() => new(settings?.Budget);

    /// <summary>The agent's model for one run: its calls are traced and counted on the run's meter.</summary>
    public IChatClient AgentFor(ModelUsageMeter meter) => new MeteredChatClient(Agent, "agent", settings!.AgentModel, meter);

    /// <summary>The judge for one run, on a model whose calls are traced and counted on the run's meter.</summary>
    public IReplyJudge CreateJudge(ModelUsageMeter meter) =>
        settings!.CreateJudge(new MeteredChatClient(
            (_judge ?? throw new InvalidOperationException(LlmSettings.MissingMessage)).Value, "judge", settings.JudgeModel, meter));

    public void Dispose()
    {
        if (_agent is { IsValueCreated: true })
            _agent.Value.Dispose();

        if (_judge is { IsValueCreated: true })
            _judge.Value.Dispose();
    }
}
