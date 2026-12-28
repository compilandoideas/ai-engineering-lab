using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Runs;

/// <summary>
/// What a run asked of the models so far, agent and judge together: how many calls, the tokens
/// sent and received, and the time spent waiting for them. All zero when a designed case played
/// the agent. Tokens are what the provider reported; a provider that reports none leaves them at zero.
/// </summary>
public sealed class ModelUsage : ValueObject
{
    public static readonly ModelUsage None = new(0, 0, 0, 0);

    public ModelUsage(int calls, long inputTokens, long outputTokens, long milliseconds)
    {
        Calls = calls;
        InputTokens = inputTokens;
        OutputTokens = outputTokens;
        Milliseconds = milliseconds;
    }

    public int Calls { get; }

    public long InputTokens { get; }

    public long OutputTokens { get; }

    public long Milliseconds { get; }

    public override string ToString() => $"{Calls} calls, {InputTokens} in, {OutputTokens} out, {Milliseconds} ms";

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Calls;
        yield return InputTokens;
        yield return OutputTokens;
        yield return Milliseconds;
    }
}
