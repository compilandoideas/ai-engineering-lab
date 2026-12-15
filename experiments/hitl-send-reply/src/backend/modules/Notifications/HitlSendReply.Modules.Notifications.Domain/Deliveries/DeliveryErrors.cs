using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Notifications.Domain.Deliveries;

public static class DeliveryErrors
{
    public static Error NotFound(Guid deliveryId) =>
        Error.NotFound("Deliveries.NotFound", $"Delivery '{deliveryId}' does not exist.");

    public static Error NotQueued(Guid deliveryId, DeliveryStatus status) =>
        Error.Conflict("Deliveries.NotQueued", $"Delivery '{deliveryId}' is already {status}.");

    // The mail server did not take the email; the delivery is still queued and will be tried again.
    public static Error NotSent(Guid deliveryId, int attempt, string reason) =>
        Error.Problem("Deliveries.NotSent", $"Attempt {attempt} of delivery '{deliveryId}' failed: {reason}");

    public static Error MailServer(string reason) =>
        Error.Problem("Deliveries.MailServer", reason);
}
