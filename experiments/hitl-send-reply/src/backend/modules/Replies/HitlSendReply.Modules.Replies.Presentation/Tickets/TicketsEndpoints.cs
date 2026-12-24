using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Common.Presentation.Endpoints;
using HitlSendReply.Common.Presentation.Results;
using HitlSendReply.Contracts.Replies.Tickets;
using HitlSendReply.Modules.Replies.Application.Tickets.GetCustomerTicket;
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

        // The one route the customer's mail client calls, from another origin: its CORS policy is
        // the host's (see CustomerCors), and it answers about one address only.
        tickets.MapGet("by-address", GetCustomerTicket)
            .WithName(nameof(GetCustomerTicket))
            .RequireCors(CustomerCors.Policy)
            .Produces<TicketDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    /// <summary>The ticket of the customer who writes from that address, with their orders.</summary>
    private static async Task<IResult> GetCustomerTicket(
        string? address,
        IQueryHandler<GetCustomerTicketQuery, TicketDto> handler,
        CancellationToken cancellationToken)
    {
        Result<TicketDto> result = await handler.Handle(new GetCustomerTicketQuery(address ?? ""), cancellationToken);

        return result.Match(Results.Ok, ApiResults.Problem);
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
