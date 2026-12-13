using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Common.Presentation.Endpoints;
using HitlSendReply.Common.Presentation.Results;
using HitlSendReply.Contracts.Replies.Runs;
using HitlSendReply.Modules.Replies.Application.Runs.GetRun;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace HitlSendReply.Modules.Replies.Presentation.Runs;

// Inside the namespace so it wins over HitlSendReply.Common.Presentation.Results.
using Results = Microsoft.AspNetCore.Http.Results;

/// <summary>A run: its status, its pending reviews and what it delivered.</summary>
internal sealed class GetRun : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("api/runs/{runId}", async (
                string runId,
                IQueryHandler<GetRunQuery, RunDto> handler,
                CancellationToken cancellationToken) =>
            {
                Result<RunDto> result = await handler.Handle(new GetRunQuery(runId), cancellationToken);

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .WithName("GetRun")
            .WithTags(Tags.Runs);
    }
}
