using HitlSendReply.Contracts.Mailbox;
using HitlSendReply.Inbox.Mailbox;

namespace HitlSendReply.Inbox.Ingestion;

/// <summary>
/// One pass over the support inbox: every unread message is saved once, marked read and handed to the
/// agent. The order is what makes it safe to repeat. A message is marked read only after it is saved,
/// so one that failed is read again on the next poll (it is not lost to a passing failure), and a
/// Message-ID already saved from the same sender is only marked read (it is never received twice).
/// A message that keeps failing is set aside after <see cref="IngestionFailures.MaxAttempts"/> polls,
/// and one not addressed to support is marked read: neither can hold the poll back.
/// </summary>
public sealed partial class InboxIngestion(
    IMailboxSource source, MailboxService mailbox, IngestionFailures failures, ILogger<InboxIngestion> logger)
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

                failures.Forget(unread.SourceId);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                await FailAsync(unread, ex, cancellationToken);
            }
        }

        return received;
    }

    private async Task<bool> ReceiveAsync(UnreadMessage unread, CancellationToken cancellationToken)
    {
        if (await mailbox.HasMessageAsync(unread.From, unread.MessageId, cancellationToken))
        {
            await source.MarkReadAsync(unread.SourceId, cancellationToken);
            LogDuplicate(unread.MessageId);
            return false;
        }

        var message = await source.ReadAsync(unread.SourceId, cancellationToken);
        if (!message.To.Contains(SupportMailbox.Address, StringComparer.OrdinalIgnoreCase))
        {
            // Matched the search some other way (support in Cc, say): not for this inbox.
            await source.MarkReadAsync(unread.SourceId, cancellationToken);
            LogNotForSupport(unread.MessageId);
            return false;
        }

        var email = await mailbox.SaveAsync(
            new ReceivedEmail(message.MessageId, message.From, message.Subject, message.Body, message.SentAt),
            cancellationToken);
        await source.MarkReadAsync(unread.SourceId, cancellationToken);
        await mailbox.HandOverAsync(email.Id, cancellationToken);
        return true;
    }

    // The message stays unread and is tried again on the next poll; the others go on. After its last
    // attempt it is marked read and logged as an error: the dead letter is the log.
    private async Task FailAsync(UnreadMessage unread, Exception ex, CancellationToken cancellationToken)
    {
        if (!failures.Fail(unread.SourceId))
        {
            LogReceiveFailed(unread.MessageId, ex.Message);
            return;
        }

        try
        {
            await source.MarkReadAsync(unread.SourceId, cancellationToken);
            failures.Forget(unread.SourceId);
            LogSetAside(unread.MessageId, unread.From, IngestionFailures.MaxAttempts, ex.Message);
        }
        catch (Exception markFailed) when (!cancellationToken.IsCancellationRequested)
        {
            LogReceiveFailed(unread.MessageId, markFailed.Message);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Message {MessageId} was already received; marked read")]
    private partial void LogDuplicate(string messageId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Message {MessageId} is not addressed to support; marked read")]
    private partial void LogNotForSupport(string messageId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Message {MessageId} not received, it stays unread: {Error}")]
    private partial void LogReceiveFailed(string messageId, string error);

    [LoggerMessage(Level = LogLevel.Error, Message = "Message {MessageId} from {From} set aside after {Attempts} failed polls, marked read and not received: {Error}")]
    private partial void LogSetAside(string messageId, string from, int attempts, string error);
}
