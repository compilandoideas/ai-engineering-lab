using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Common.Presentation.Endpoints;
using HitlSendReply.Common.Presentation.Results;
using HitlSendReply.Contracts.Replies.Runs;
using HitlSendReply.Modules.Replies.Application.Runs.ReviewRun;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace HitlSendReply.Modules.Replies.Presentation.Runs;

// Inside the namespace so it wins over HitlSendReply.Common.Presentation.Results.
using Results = Microsoft.AspNetCore.Http.Results;

/// <summary>A person's verdict on one of the run's pending reviews: approve, reject or edit.</summary>
internal sealed class ReviewRun : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("api/runs/{runId}/reviews/{callId}", async (
                string runId,
                string callId,
                ReviewRequest review,
                ICommandHandler<ReviewRunCommand, RunDto> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ReviewRunCommand(runId, callId, review.Approved, review.Reason, review.EditedText, review.Reviewer);

                Result<RunDto> result = await handler.Handle(command, cancellationToken);

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .WithName("ReviewRun")
            .WithTags(Tags.Runs);
    }
}
