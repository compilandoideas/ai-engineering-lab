namespace HitlSendReply.Contracts.Orders;

/// <summary>
/// The new status of an order (Processing, Shipped, Delivered or Cancelled) with its dates. A
/// Shipped or Delivered order needs the day it left; a Processing one has none.
/// </summary>
public sealed record ChangeOrderStatusRequest(
    string Status,
    DateOnly? ShippedOn,
    DateOnly? EstimatedDelivery);
