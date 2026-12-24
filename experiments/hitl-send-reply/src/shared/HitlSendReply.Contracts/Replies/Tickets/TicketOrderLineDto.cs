namespace HitlSendReply.Contracts.Replies.Tickets;

public sealed record TicketOrderLineDto(
    string Name,
    int Quantity,
    decimal UnitPrice,
    decimal Subtotal);
