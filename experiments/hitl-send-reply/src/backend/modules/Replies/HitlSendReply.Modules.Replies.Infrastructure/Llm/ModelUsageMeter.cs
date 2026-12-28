using HitlSendReply.Modules.Replies.Application.Abstractions.Sessions;
using HitlSendReply.Modules.Replies.Domain.Runs;

namespace HitlSendReply.Modules.Replies.Infrastructure.Llm;

/// <summary>The count of one run. The agent and the judge may call their models at the same time.</summary>
public sealed class ModelUsageMeter : IModelUsageMeter
{
    private readonly Lock _lock = new();
    private ModelUsage _usage = ModelUsage.None;

    public void Add(long inputTokens, long outputTokens, TimeSpan elapsed)
    {
        lock (_lock)
        {
            _usage = new ModelUsage(
                _usage.Calls + 1,
                _usage.InputTokens + inputTokens,
                _usage.OutputTokens + outputTokens,
                _usage.Milliseconds + (long)elapsed.TotalMilliseconds);
        }
    }

    public ModelUsage Snapshot()
    {
        lock (_lock)
        {
            return _usage;
        }
    }
}
