using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Runs;

/// <summary>
/// What drafted and judged a run: the model of the agent, the model of the judge, and a fingerprint
/// of the instructions both were given. With it a reply can be traced to the exact prompt that
/// produced it, and two runs can be told apart when a prompt or a model changes. All empty when a
/// designed case played the agent.
/// </summary>
public sealed class RunProvenance : ValueObject
{
    public static readonly RunProvenance None = new("", "", "");

    public RunProvenance(string agentModel, string judgeModel, string promptVersion)
    {
        AgentModel = agentModel;
        JudgeModel = judgeModel;
        PromptVersion = promptVersion;
    }

    public string AgentModel { get; }

    public string JudgeModel { get; }

    /// <summary>A short hash of the agent's and the judge's instructions; it changes when either does.</summary>
    public string PromptVersion { get; }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return AgentModel;
        yield return JudgeModel;
        yield return PromptVersion;
    }
}
