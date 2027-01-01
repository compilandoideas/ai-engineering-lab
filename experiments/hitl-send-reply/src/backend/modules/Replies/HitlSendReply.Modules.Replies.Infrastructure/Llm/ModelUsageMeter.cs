using HitlSendReply.Modules.Replies.Application.Abstractions.Sessions;
using HitlSendReply.Modules.Replies.Domain.Runs;

namespace HitlSendReply.Modules.Replies.Infrastructure.Llm;

/// <summary>
/// The count of one run, and the budget it may not pass. The agent and the judge may call their
/// models at the same time.
/// </summary>
public sealed class ModelUsageMeter(ModelBudget? budget = null) : IModelUsageMeter
{
    private readonly ModelBudget _budget = budget ?? ModelBudget.Unlimited;
    private readonly Lock _lock = new();
    private ModelUsage _usage = ModelUsage.None;

    /// <summary>
    /// Refuses the next call when the run already made its calls or used its tokens. Checked before
    /// the call, with what the earlier ones reported: the call that crosses the token limit is the last.
    /// </summary>
    public void EnsureWithinBudget()
    {
        var usage = Snapshot();

        if (_budget.MaxCalls > 0 && usage.Calls >= _budget.MaxCalls)
            throw new ModelBudgetExceededException($"The run reached its limit of {_budget.MaxCalls} calls to the models.");

        if (_budget.MaxTokens > 0 && usage.InputTokens + usage.OutputTokens >= _budget.MaxTokens)
            throw new ModelBudgetExceededException($"The run reached its limit of {_budget.MaxTokens} tokens.");
    }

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
