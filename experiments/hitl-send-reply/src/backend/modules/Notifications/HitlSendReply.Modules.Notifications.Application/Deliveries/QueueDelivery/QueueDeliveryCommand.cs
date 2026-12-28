using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Notifications.Domain.Deliveries;

namespace HitlSendReply.Modules.Notifications.Application.Deliveries.QueueDelivery;

/// <summary>Queues the email of a sent reply. Answers the delivery's id, the same one for the same reply.</summary>
public sealed record QueueDeliveryCommand(
    string RunId,
    string TicketId,
    string TextHash,
    string Recipient,
    string Subject,
    string Body,
    string? Language,
    string? CustomerMessage = null)
    : ICommand<DeliveryId>;
