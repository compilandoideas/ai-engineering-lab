namespace HitlSendReply.Contracts.Orders;

/// <summary>An order with its products. Total is the sum of the lines' subtotals.</summary>
public sealed record OrderDto(
    Guid Id,
    Guid CustomerId,
    string CustomerName,
    string CustomerAddress,
    string Number,
    string Status,
    DateOnly? ShippedOn,
    DateOnly? EstimatedDelivery,
    decimal Total,
    string Currency,
    IReadOnlyList<OrderLineDto> Lines);
