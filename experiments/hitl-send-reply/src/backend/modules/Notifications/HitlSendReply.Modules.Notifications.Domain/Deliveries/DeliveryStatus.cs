namespace HitlSendReply.Modules.Notifications.Domain.Deliveries;

/// <summary>
/// Queued: waiting for an attempt. Sending: one attempt has claimed it and is talking to the mail
/// server. Delivered and Failed are final.
/// </summary>
public enum DeliveryStatus { Queued, Delivered, Failed, Sending }
