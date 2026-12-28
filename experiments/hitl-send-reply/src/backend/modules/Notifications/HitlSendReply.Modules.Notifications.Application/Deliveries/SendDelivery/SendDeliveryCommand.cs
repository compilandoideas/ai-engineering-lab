using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Notifications.Domain.Deliveries;

namespace HitlSendReply.Modules.Notifications.Application.Deliveries.SendDelivery;

/// <summary>
/// Tries to hand a queued delivery to the mail server. Answers where it ended (Delivered or Failed);
/// a failure result means this attempt failed and the delivery waits for the next one.
/// </summary>
public sealed record SendDeliveryCommand(
    DeliveryId DeliveryId)
    : ICommand<DeliveryStatus>;
