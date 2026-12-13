namespace HitlSendReply.Contracts.Replies.Tickets;

public sealed record OrderDto(
    string Id,
    string Status,
    DateOnly? ShippedOn,
    DateOnly? EstimatedDelivery,
    decimal Total,
    string Currency);
