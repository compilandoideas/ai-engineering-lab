using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Common.Presentation.Endpoints;
using HitlSendReply.Common.Presentation.Results;
using HitlSendReply.Contracts.Replies;
using HitlSendReply.Modules.Replies.Application.Runs.GetRun;
using HitlSendReply.Modules.Replies.Application.Runs.ReceiveInboundEmail;
using HitlSendReply.Modules.Replies.Application.Runs.ReviewRun;
using HitlSendReply.Modules.Replies.Application.Tickets.ListTickets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace HitlSendReply.Modules.Replies.Presentation;

// Inside the namespace so it wins over HitlSendReply.Common.Presentation.Results.
using Results = Microsoft.AspNetCore.Http.Results;

/// <summary>
/// The Replies module's three groups:
/// <para><c>api/inbound-emails</c> is the webhook an email provider calls when support receives an email.</para>
/// <para><c>api/runs</c> reads a run and takes a person's verdict on one of its pending reviews.</para>
/// <para><c>api/tickets</c> lists the sample tickets, which the inbox offers as senders for a new email.</para>
/// </summary>
public sealed class RepliesEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        MapInboundEmailEndpoints(app);
        MapRunEndpoints(app);
        MapTicketEndpoints(app);
    }

    private static void MapInboundEmailEndpoints(IEndpointRouteBuilder app)
    {
        RouteGroupBuilder inbound = app.MapGroup("api/inbound-emails").WithTags("Inbound");

        // 202 when a run was registered (it starts in the background), 200 for Unmatched and Duplicate.
        inbound.MapPost(string.Empty, async (
                InboundEmailRequest email,
                ICommandHandler<ReceiveInboundEmailCommand, InboundEmailResult> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ReceiveInboundEmailCommand(email.EmailId, email.From, email.Subject, email.Body);

                Result<InboundEmailResult> result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    received => received.Status == InboundEmailStatus.Started
                        ? Results.Accepted($"/api/runs/{received.RunId}", received)
                        : Results.Ok(received),
                    ApiResults.Problem);
            })
            .WithName("ReceiveInboundEmail")
            .Produces<InboundEmailResult>(StatusCodes.Status202Accepted)
            .Produces<InboundEmailResult>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);
    }

    private static void MapRunEndpoints(IEndpointRouteBuilder app)
    {
        RouteGroupBuilder runs = app.MapGroup("api/runs").WithTags("Runs");

        runs.MapGet("{runId}", async (
                string runId,
                IQueryHandler<GetRunQuery, RunDto> handler,
                CancellationToken cancellationToken) =>
            {
                Result<RunDto> result = await handler.Handle(new GetRunQuery(runId), cancellationToken);

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .WithName("GetRun");

        runs.MapPost("{runId}/reviews/{callId}", async (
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
            .WithName("ReviewRun");
    }

    private static void MapTicketEndpoints(IEndpointRouteBuilder app)
    {
        RouteGroupBuilder tickets = app.MapGroup("api/tickets").WithTags("Catalog");

        tickets.MapGet(string.Empty, async (
                string? lang,
                IQueryHandler<ListTicketsQuery, IReadOnlyList<TicketDto>> handler,
                CancellationToken cancellationToken) =>
            {
                Result<IReadOnlyList<TicketDto>> result = await handler.Handle(new ListTicketsQuery(lang), cancellationToken);

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .WithName("ListTickets");
    }
}
