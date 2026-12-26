namespace HitlSendReply.Common.Application.Orders;

/// <summary>One order as other modules see it. Status is Processing, Shipped, Delivered or Cancelled.</summary>
public sealed record OrderFacts(
    string Number,
    string Status,
    DateOnly? ShippedOn,
    DateOnly? EstimatedDelivery,
    decimal Total,
    string Currency,
    DateTimeOffset CreatedAt,
    IReadOnlyList<OrderLineFacts> Lines);
