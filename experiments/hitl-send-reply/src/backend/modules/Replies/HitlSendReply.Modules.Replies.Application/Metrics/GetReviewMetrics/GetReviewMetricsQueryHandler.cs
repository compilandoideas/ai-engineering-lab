using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Contracts.Replies.Metrics;
using HitlSendReply.Modules.Replies.Application.Abstractions.Metrics;

namespace HitlSendReply.Modules.Replies.Application.Metrics.GetReviewMetrics;

/// <summary>The agent's numbers, counted from the audit of every run and from the runs themselves.</summary>
internal sealed class GetReviewMetricsQueryHandler(IReviewRecords records) : IQueryHandler<GetReviewMetricsQuery, ReviewMetricsDto>
{
    public async Task<Result<ReviewMetricsDto>> Handle(GetReviewMetricsQuery query, CancellationToken cancellationToken)
    {
        var events = await records.EventsAsync(cancellationToken);
        var totals = await records.RunTotalsAsync(cancellationToken);

        return ReviewMetrics.From(events, totals);
    }
}
