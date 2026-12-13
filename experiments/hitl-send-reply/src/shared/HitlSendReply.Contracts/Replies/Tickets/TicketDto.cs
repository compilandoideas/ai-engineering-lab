namespace HitlSendReply.Contracts.Replies.Tickets;

public sealed record TicketDto(
    string Id,
    string CustomerAddress,
    string Channel,
    bool IsClosed,
    string Language,
    OrderDto Order);
