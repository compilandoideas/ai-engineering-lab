namespace HitlSendReply.Contracts.Orders;

public sealed record CreateOrderLineRequest(
    string Name,
    int Quantity,
    decimal UnitPrice);
