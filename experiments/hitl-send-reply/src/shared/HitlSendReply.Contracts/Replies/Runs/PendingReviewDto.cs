namespace HitlSendReply.Contracts.Replies.Runs;

/// <summary>What the reviewer must see: the exact text, where it goes (from the ticket) and why it stopped.</summary>
public sealed record PendingReviewDto(
    string CallId,
    string TicketId,
    string Recipient,
    string Channel,
    string Text,
    DecisionDto Decision);
