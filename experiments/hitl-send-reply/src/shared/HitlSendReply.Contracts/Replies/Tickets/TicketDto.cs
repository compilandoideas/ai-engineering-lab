namespace HitlSendReply.Contracts.Replies.Tickets;

/// <summary>A ticket with every order of its customer, most recent first.</summary>
public sealed record TicketDto(
    string Id,
    string CustomerAddress,
    string CustomerName,
    string Channel,
    bool IsClosed,
    string Language,
    IReadOnlyList<TicketOrderDto> Orders);
