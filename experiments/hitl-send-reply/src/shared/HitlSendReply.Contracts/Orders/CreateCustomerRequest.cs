namespace HitlSendReply.Contracts.Orders;

/// <summary>Language is "en" or "es"; English when missing.</summary>
public sealed record CreateCustomerRequest(
    string Name,
    string Address,
    string? Language);
