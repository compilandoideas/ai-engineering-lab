namespace HitlSendReply.Contracts.Orders;

public sealed record OrderLineDto(
    string Name,
    int Quantity,
    decimal UnitPrice,
    decimal Subtotal);
