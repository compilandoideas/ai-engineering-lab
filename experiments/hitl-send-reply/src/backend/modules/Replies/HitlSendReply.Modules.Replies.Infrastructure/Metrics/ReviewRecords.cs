using HitlSendReply.Modules.Replies.Application.Abstractions.Metrics;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace HitlSendReply.Modules.Replies.Infrastructure.Metrics;

/// <summary>The audit of every run and the totals of the runs, from Postgres.</summary>
internal sealed class ReviewRecords(IDbContextFactory<RepliesDbContext> contexts) : IReviewRecords
{
    public async Task<IReadOnlyList<ReviewEvent>> EventsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);

        return await db.AuditEntries.AsNoTracking()
            .OrderBy(a => a.Id)
            .Select(a => new ReviewEvent(a.RunId, a.CallId, a.At, a.Event, a.Outcome, a.Stage))
            .ToListAsync(cancellationToken);
    }

    public async Task<RunTotals> RunTotalsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);

        // What waits for a person is what the open runs say, not the audit: a run closed as failed
        // (the API restarted) left decisions nobody can review any more.
        var pending = await db.Runs.AsNoTracking()
            .Where(r => r.Status == RunStatus.AwaitingReview)
            .Select(r => r.PendingReviews)
            .ToListAsync(cancellationToken);

        var totals = await db.Runs.AsNoTracking()
            .GroupBy(_ => 1)
            .Select(runs => new
            {
                Runs = runs.Count(),
                Live = runs.Count(r => r.Mode == RunMode.Live),
                Failed = runs.Count(r => r.Status == RunStatus.Failed),
                Calls = runs.Sum(r => r.ModelCalls),
                Input = runs.Sum(r => r.InputTokens),
                Output = runs.Sum(r => r.OutputTokens),
                Milliseconds = runs.Sum(r => r.ModelMilliseconds),
            })
            .FirstOrDefaultAsync(cancellationToken);

        return totals is null
            ? RunTotals.None
            : new RunTotals(
                totals.Runs,
                totals.Live,
                totals.Failed,
                pending.Sum(reviews => reviews.Count),
                totals.Calls,
                totals.Input,
                totals.Output,
                totals.Milliseconds);
    }
}
