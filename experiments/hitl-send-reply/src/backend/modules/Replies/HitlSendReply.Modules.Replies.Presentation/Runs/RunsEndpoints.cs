using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Common.Presentation.Endpoints;
using HitlSendReply.Common.Presentation.Results;
using HitlSendReply.Contracts.Replies.InboundEmails;
using HitlSendReply.Contracts.Replies.Runs;
using HitlSendReply.Modules.Replies.Application.Runs.GetRun;
using HitlSendReply.Modules.Replies.Application.Runs.ReceiveInboundEmail;
using HitlSendReply.Modules.Replies.Application.Runs.ReviewRun;
using HitlSendReply.Modules.Replies.Domain.Runs;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace HitlSendReply.Modules.Replies.Presentation.Runs;

/// <summary>The run's HTTP API: one route per use case, each mapping its request to a command or query.</summary>
internal sealed class RunsEndpoints : IEndpoint
{
    /// <summary>The rate limit the webhook asks for; the host defines how many emails a minute it is.</summary>
    public const string InboundEmailsRateLimit = "inbound-emails";

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api").WithTags(Tags.Runs);

        api.MapPost("inbound-emails", ReceiveInboundEmail)
            .WithName(nameof(ReceiveInboundEmail))
            .RequireRateLimiting(InboundEmailsRateLimit)
            .WithMetadata(new SignedWebhook())
            .Produces<InboundEmailResult>(StatusCodes.Status202Accepted)
            .Produces<InboundEmailResult>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        api.MapGet("runs/{runId}", GetRun)
            .WithName(nameof(GetRun));

        api.MapPost("runs/{runId}/reviews/{callId}", ReviewRun)
            .WithName(nameof(ReviewRun));
    }

    /// <summary>
    /// The webhook an email provider calls when support receives an email. 202 when a run was registered
    /// (it starts in the background), 200 for Unmatched and Duplicate.
    /// </summary>
    private static async Task<IResult> ReceiveInboundEmail(
        InboundEmailRequest email,
        ICommandHandler<ReceiveInboundEmailCommand, InboundEmailResult> handler,
        CancellationToken cancellationToken)
    {
        var command = new ReceiveInboundEmailCommand(email.EmailId, email.From, email.Subject, email.Body);

        Result<InboundEmailResult> result = await handler.Handle(command, cancellationToken);

        return result.Match(
            received => received.Status == InboundEmailStatus.Started
                ? Results.Accepted($"/api/runs/{received.RunId}", received)
                : Results.Ok(received),
            ApiResults.Problem);
    }

    /// <summary>A run: its status, its pending reviews and what it delivered.</summary>
    private static async Task<IResult> GetRun(
        string runId,
        IQueryHandler<GetRunQuery, RunDto> handler,
        CancellationToken cancellationToken)
    {
        Result<RunDto> result = await handler.Handle(new GetRunQuery(new RunId(runId)), cancellationToken);

        return result.Match(Results.Ok, ApiResults.Problem);
    }

    /// <summary>A person's verdict on one of the run's pending reviews: approve, reject or edit.</summary>
    private static async Task<IResult> ReviewRun(
        string runId,
        string callId,
        ReviewRequest review,
        ICommandHandler<ReviewRunCommand> handler,
        CancellationToken cancellationToken)
    {
        var command = new ReviewRunCommand(new RunId(runId), callId, review.Approved, review.Reason, review.EditedText, review.Reviewer);

        Result result = await handler.Handle(command, cancellationToken);

        return result.Match(Results.NoContent, ApiResults.Problem);
    }
}
