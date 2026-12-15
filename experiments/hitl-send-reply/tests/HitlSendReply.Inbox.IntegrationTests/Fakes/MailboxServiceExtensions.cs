using HitlSendReply.Contracts.Mailbox;
using HitlSendReply.Inbox.Mailbox;

namespace HitlSendReply.Inbox.IntegrationTests.Fakes;

/// <summary>What the poller does with one new email, without a mail server: save it, then hand it to the agent.</summary>
internal static class MailboxServiceExtensions
{
    public static async Task<EmailRowDto> ReceiveAsync(this MailboxService mailbox, ComposeEmailRequest email, CancellationToken cancellationToken)
    {
        var saved = await mailbox.SaveAsync(
            new ReceivedEmail($"{Guid.NewGuid():n}@customer.example", email.From, email.Subject, email.Body, default),
            cancellationToken);
        return (await mailbox.HandOverAsync(saved.Id, cancellationToken))!;
    }
}
