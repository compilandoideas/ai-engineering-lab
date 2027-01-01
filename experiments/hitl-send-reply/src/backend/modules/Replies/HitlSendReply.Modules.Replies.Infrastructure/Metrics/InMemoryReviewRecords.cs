using HitlSendReply.Modules.Replies.Application.Abstractions.Metrics;

namespace HitlSendReply.Modules.Replies.Infrastructure.Metrics;

/// <summary>Without a database nothing outlives its run, so there is nothing to count.</summary>
public sealed class InMemoryReviewRecords : IReviewRecords
{
    public Task<IReadOnlyList<ReviewEvent>> EventsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ReviewEvent>>([]);

    public Task<RunTotals> RunTotalsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(RunTotals.None);
}
