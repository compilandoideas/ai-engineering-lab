using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Common.Presentation.Endpoints;
using HitlSendReply.Common.Presentation.Results;
using HitlSendReply.Contracts.Replies.Tickets;
using HitlSendReply.Modules.Replies.Application.Tickets.ListTickets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace HitlSendReply.Modules.Replies.Presentation.Tickets;

// Inside the namespace so it wins over HitlSendReply.Common.Presentation.Results.
using Results = Microsoft.AspNetCore.Http.Results;

/// <summary>The sample tickets, which the inbox offers as senders for a new email.</summary>
internal sealed class ListTickets : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("api/tickets", async (
                string? lang,
                IQueryHandler<ListTicketsQuery, IReadOnlyList<TicketDto>> handler,
                CancellationToken cancellationToken) =>
            {
                Result<IReadOnlyList<TicketDto>> result = await handler.Handle(new ListTicketsQuery(lang), cancellationToken);

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .WithName("ListTickets")
            .WithTags(Tags.Catalog);
    }
}
