namespace HitlSendReply.Contracts.Replies.InboundEmails;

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
