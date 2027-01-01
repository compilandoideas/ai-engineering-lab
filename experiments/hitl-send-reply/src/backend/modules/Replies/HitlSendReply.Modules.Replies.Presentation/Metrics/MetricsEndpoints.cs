using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Common.Presentation.Endpoints;
using HitlSendReply.Common.Presentation.Results;
using HitlSendReply.Contracts.Replies.Metrics;
using HitlSendReply.Modules.Replies.Application.Metrics.GetReviewMetrics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace HitlSendReply.Modules.Replies.Presentation.Metrics;

/// <summary>The agent's numbers over every run: what went out alone, what people changed, what it cost.</summary>
internal sealed class MetricsEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGroup("api/metrics").WithTags(Tags.Metrics)
            .MapGet("review", GetReviewMetrics)
            .WithName(nameof(GetReviewMetrics))
            .Produces<ReviewMetricsDto>();

    private static async Task<IResult> GetReviewMetrics(
        IQueryHandler<GetReviewMetricsQuery, ReviewMetricsDto> handler,
        CancellationToken cancellationToken)
    {
        Result<ReviewMetricsDto> result = await handler.Handle(new GetReviewMetricsQuery(), cancellationToken);

        return result.Match(Results.Ok, ApiResults.Problem);
    }
}
