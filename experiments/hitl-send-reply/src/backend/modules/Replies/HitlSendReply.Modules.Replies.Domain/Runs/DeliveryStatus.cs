namespace HitlSendReply.Modules.Replies.Domain.Runs;

/// <summary>
/// Where a sent reply stands with the channel that carries it to the customer: Queued when the run
/// sends it, then Delivered or Failed as the channel (the Notifications module, for email) reports.
/// </summary>
public enum DeliveryStatus { Queued, Delivered, Failed }
