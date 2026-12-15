namespace HitlSendReply.Modules.Notifications.Domain.Deliveries;

/// <summary>Queued: waiting for the mail server (or for another attempt). Delivered and Failed are final.</summary>
public enum DeliveryStatus { Queued, Delivered, Failed }
