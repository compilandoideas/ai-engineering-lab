namespace HitlSendReply.Contracts.Orders;

/// <summary>
/// Status is one of Processing, Shipped, Delivered, Cancelled. Number is optional: without it the
/// order gets the next free one of that customer.
/// </summary>
public sealed record CreateOrderRequest(
    Guid CustomerId,
    string? Number,
    string Status,
    DateOnly? ShippedOn,
    DateOnly? EstimatedDelivery,
    IReadOnlyList<CreateOrderLineRequest> Lines);
