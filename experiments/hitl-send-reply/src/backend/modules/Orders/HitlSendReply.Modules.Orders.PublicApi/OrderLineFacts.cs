namespace HitlSendReply.Modules.Orders.PublicApi;

/// <summary>One product of an order: what it is, how many and at what price each.</summary>
public sealed record OrderLineFacts(
    string Name,
    int Quantity,
    decimal UnitPrice);
