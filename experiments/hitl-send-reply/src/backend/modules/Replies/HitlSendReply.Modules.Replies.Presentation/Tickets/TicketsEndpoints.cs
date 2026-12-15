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

/// <summary>The tickets' HTTP API: one route per use case.</summary>
internal sealed class TicketsEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var tickets = app.MapGroup("api/tickets").WithTags(Tags.Tickets);

        tickets.MapGet("", ListTickets)
            .WithName(nameof(ListTickets));
    }

    /// <summary>The sample tickets, which the inbox offers as senders for a new email.</summary>
    private static async Task<IResult> ListTickets(
        string? lang,
        IQueryHandler<ListTicketsQuery, IReadOnlyList<TicketDto>> handler,
        CancellationToken cancellationToken)
    {
        Result<IReadOnlyList<TicketDto>> result = await handler.Handle(new ListTicketsQuery(lang), cancellationToken);

        return result.Match(Results.Ok, ApiResults.Problem);
    }
}
