namespace HitlSendReply.Common.Application.Orders;

/// <summary>One product of an order: what it is, how many and at what price each.</summary>
public sealed record OrderLineFacts(
    string Name,
    int Quantity,
    decimal UnitPrice);
