using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Notifications.Domain.Deliveries;

public static class DeliveryErrors
{
    public static Error NotFound(DeliveryId deliveryId) =>
        Error.NotFound("Deliveries.NotFound", $"Delivery '{deliveryId}' does not exist.");

    public static Error NotQueued(DeliveryId deliveryId, DeliveryStatus status) =>
        Error.Conflict("Deliveries.NotQueued", $"Delivery '{deliveryId}' is already {status}.");

    // Its outcome can only be recorded by the attempt that claimed it.
    public static Error NotClaimed(DeliveryId deliveryId, DeliveryStatus status) =>
        Error.Conflict("Deliveries.NotClaimed", $"Delivery '{deliveryId}' is {status}: no attempt has claimed it.");

    // The mail server did not take the email; the delivery is still queued and will be tried again.
    public static Error NotSent(DeliveryId deliveryId, int attempt, string reason) =>
        Error.Problem("Deliveries.NotSent", $"Attempt {attempt} of delivery '{deliveryId}' failed: {reason}");

    public static Error MailServer(string reason) =>
        Error.Problem("Deliveries.MailServer", reason);
}
