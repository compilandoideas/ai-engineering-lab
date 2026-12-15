using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Contracts.Replies.Tickets;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;

namespace HitlSendReply.Modules.Replies.Application.Tickets.ListTickets;

internal sealed class ListTicketsQueryHandler(ITicketDirectory directory) : IQueryHandler<ListTicketsQuery, IReadOnlyList<TicketDto>>
{
    public async Task<Result<IReadOnlyList<TicketDto>>> Handle(ListTicketsQuery query, CancellationToken cancellationToken)
    {
        var language = string.Equals(query.Lang, "es", StringComparison.OrdinalIgnoreCase) ? Language.Es : Language.En;
        IReadOnlyList<TicketDto> tickets = (await directory.ForAsync(language, cancellationToken)).Select(t =>
            new TicketDto(t.Id, t.CustomerAddress, t.Channel.ToString(), t.IsClosed, t.Language.ToString().ToLowerInvariant(),
                new OrderDto(t.Order.Id, t.Order.Status.ToString(), t.Order.ShippedOn, t.Order.EstimatedDelivery, t.Order.Total, t.Order.Currency)))
            .ToList();
        return Result.Success(tickets);
    }
}
