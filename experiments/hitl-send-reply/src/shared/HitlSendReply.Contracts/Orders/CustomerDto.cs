namespace HitlSendReply.Contracts.Orders;

public sealed record CustomerDto(
    Guid Id,
    string Name,
    string Address,
    string Language);
