using HitlSendReply.Contracts.Replies.Tickets;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Application.Services;

/// <summary>A ticket as the HTTP contract shows it: with every order of its customer and their products.</summary>
internal static class TicketMappings
{
    public static TicketDto ToDto(this Ticket ticket) => new(
        ticket.Id.Value,
        ticket.CustomerAddress,
        ticket.CustomerName,
        ticket.Channel.ToString(),
        ticket.IsClosed,
        ticket.Language.ToString().ToLowerInvariant(),
        [.. ticket.Orders.Select(ToDto)]);

    private static TicketOrderDto ToDto(Order order) => new(
        order.Id,
        order.Status.ToString(),
        order.ShippedOn,
        order.EstimatedDelivery,
        order.Total,
        order.Currency,
        [.. order.Lines.Select(line => new TicketOrderLineDto(line.Name, line.Quantity, line.UnitPrice, line.Subtotal))]);
}
