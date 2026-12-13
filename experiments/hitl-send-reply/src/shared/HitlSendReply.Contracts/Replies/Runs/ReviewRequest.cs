namespace HitlSendReply.Contracts.Replies.Runs;

/// <summary>
/// A person's verdict on one pending review. A rejection needs a reason: the agent reads it to
/// rewrite. EditedText approves the reviewer's own version, which passes the deterministic rules again.
/// </summary>
public sealed record ReviewRequest(
    bool Approved,
    string? Reason,
    string Reviewer,
    string? EditedText = null);
