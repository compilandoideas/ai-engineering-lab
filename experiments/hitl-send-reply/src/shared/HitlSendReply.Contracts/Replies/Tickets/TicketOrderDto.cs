namespace HitlSendReply.Contracts.Replies.Tickets;

/// <summary>One order of a ticket's customer, with its products.</summary>
public sealed record TicketOrderDto(
    string Id,
    string Status,
    DateOnly? ShippedOn,
    DateOnly? EstimatedDelivery,
    decimal Total,
    string Currency,
    IReadOnlyList<TicketOrderLineDto> Lines);
