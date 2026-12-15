using HitlSendReply.Contracts.Mailbox;
using HitlSendReply.Inbox.Mailbox;

namespace HitlSendReply.Inbox.Ingestion;

/// <summary>
/// One pass over the support inbox: every unread message is saved once, marked read and handed to the
/// agent. The order is what makes it safe to repeat. A message is marked read only after it is saved,
/// so one that failed is read again on the next poll (it is never lost), and a Message-ID already
/// saved is only marked read (it is never received twice).
/// </summary>
public sealed partial class InboxIngestion(IMailboxSource source, MailboxService mailbox, ILogger<InboxIngestion> logger)
{
    /// <summary>How many new emails were received.</summary>
    public async Task<int> PollAsync(CancellationToken cancellationToken)
    {
        var received = 0;
        foreach (var unread in await source.ListUnreadAsync(SupportMailbox.Address, cancellationToken))
        {
            try
            {
                if (await ReceiveAsync(unread, cancellationToken))
                {
                    received++;
                }
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                // The message stays unread and is tried again on the next poll; the others go on.
                LogReceiveFailed(unread.MessageId, ex.Message);
            }
        }

        return received;
    }

    private async Task<bool> ReceiveAsync(UnreadMessage unread, CancellationToken cancellationToken)
    {
        if (await mailbox.HasMessageAsync(unread.MessageId, cancellationToken))
        {
            await source.MarkReadAsync(unread.SourceId, cancellationToken);
            LogDuplicate(unread.MessageId);
            return false;
        }

        var message = await source.ReadAsync(unread.SourceId, cancellationToken);
        if (!message.To.Contains(SupportMailbox.Address, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        var email = await mailbox.SaveAsync(
            new ReceivedEmail(message.MessageId, message.From, message.Subject, message.Body, message.SentAt),
            cancellationToken);
        await source.MarkReadAsync(unread.SourceId, cancellationToken);
        await mailbox.HandOverAsync(email.Id, cancellationToken);
        return true;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Message {MessageId} was already received; marked read")]
    private partial void LogDuplicate(string messageId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Message {MessageId} not received, it stays unread: {Error}")]
    private partial void LogReceiveFailed(string messageId, string error);
}
