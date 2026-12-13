namespace HitlSendReply.Contracts.Replies;

/// <summary>
/// What an email provider's inbound webhook posts. EmailId makes the call idempotent: a provider
/// (or a queue) that delivers twice starts one run.
/// </summary>
public sealed record InboundEmailRequest(
    string EmailId,
    string From,
    string Subject,
    string Body,
    DateTimeOffset ReceivedAt);

/// <summary>
/// A person's verdict on one pending review. A rejection needs a reason: the agent reads it to
/// rewrite. EditedText approves the reviewer's own version, which passes the deterministic rules again.
/// </summary>
public sealed record ReviewRequest(
    bool Approved,
    string? Reason,
    string Reviewer,
    string? EditedText = null);
