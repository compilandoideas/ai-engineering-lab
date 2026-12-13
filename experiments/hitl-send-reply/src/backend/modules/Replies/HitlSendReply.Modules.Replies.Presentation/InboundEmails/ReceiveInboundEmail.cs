using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Common.Presentation.Endpoints;
using HitlSendReply.Common.Presentation.Results;
using HitlSendReply.Contracts.Replies.InboundEmails;
using HitlSendReply.Modules.Replies.Application.Runs.ReceiveInboundEmail;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace HitlSendReply.Modules.Replies.Presentation.InboundEmails;

// Inside the namespace so it wins over HitlSendReply.Common.Presentation.Results.
using Results = Microsoft.AspNetCore.Http.Results;

/// <summary>
/// The webhook an email provider calls when support receives an email. 202 when a run was registered
/// (it starts in the background), 200 for Unmatched and Duplicate.
/// </summary>
internal sealed class ReceiveInboundEmail : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("api/inbound-emails", async (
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
            .WithTags(Tags.Inbound)
            .Produces<InboundEmailResult>(StatusCodes.Status202Accepted)
            .Produces<InboundEmailResult>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);
    }
}
