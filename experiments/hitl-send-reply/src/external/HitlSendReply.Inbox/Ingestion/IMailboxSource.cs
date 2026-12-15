namespace HitlSendReply.Inbox.Ingestion;

/// <summary>
/// Where inbound email is read from: a mailbox the Inbox service polls. Mailpit in the demo
/// (<see cref="MailpitMailboxSource"/>); IMAP, the Gmail API or Microsoft Graph would be other
/// implementations of the same three calls. A message stays unread until it is marked: what was not
/// saved is read again on the next poll.
/// </summary>
public interface IMailboxSource
{
    /// <summary>The unread messages addressed to <paramref name="address"/>, oldest first.</summary>
    Task<IReadOnlyList<UnreadMessage>> ListUnreadAsync(string address, CancellationToken cancellationToken);

    Task<SourceMessage> ReadAsync(string sourceId, CancellationToken cancellationToken);

    Task MarkReadAsync(string sourceId, CancellationToken cancellationToken);
}

/// <summary>A message waiting in the source: its id there, its Message-ID header and who sent it.</summary>
public sealed record UnreadMessage(
    string SourceId,
    string MessageId,
    string From);

/// <summary>A whole message as the source gives it. <c>SentAt</c> is the Date header.</summary>
public sealed record SourceMessage(
    string SourceId,
    string MessageId,
    string From,
    IReadOnlyList<string> To,
    string Subject,
    string Body,
    DateTimeOffset SentAt);
