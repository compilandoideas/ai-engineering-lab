namespace HitlSendReply.Contracts.Replies.Runs;

/// <summary>A reply that left for the customer. DeliveryStatus: Queued, Delivered or Failed (then DeliveryError says why).</summary>
public sealed record SentReplyDto(
    string TicketId,
    string Recipient,
    string Channel,
    string Text,
    string TextHash,
    DateTimeOffset SentAt,
    string DeliveryStatus,
    string? DeliveryError);
