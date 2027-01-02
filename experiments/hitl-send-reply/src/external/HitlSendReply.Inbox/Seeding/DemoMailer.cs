using MailKit;
using HitlSendReply.Contracts.Mailbox;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using MimeKit.Utils;

namespace HitlSendReply.Inbox.Seeding;

/// <summary>
/// Sends an email to support as its customer would (the demo emails, and the ones written in the
/// simulator): over SMTP to the mail server (Mailpit),
/// which the poller then reads like any other. The "mailpit" connection string from the AppHost
/// (Endpoint=smtp://host:port) says where; Mailpit speaks no TLS.
/// </summary>
public sealed class DemoMailer(IConfiguration configuration)
{
    public const string MailServerName = "mailpit";

    /// <summary>Sends the email and returns its Message-ID.</summary>
    public async Task<string> SendAsync(string from, string subject, string body, DateTimeOffset sentAt, CancellationToken cancellationToken)
    {
        var server = MailServer(configuration.GetConnectionString(MailServerName)
            ?? throw new InvalidOperationException($"The \"{MailServerName}\" connection string is not configured."));

        var messageId = MimeUtils.GenerateMessageId("customer.example");
        var message = new MimeMessage
        {
            MessageId = messageId,
            Date = sentAt,
            Subject = subject,
            Body = new TextPart("plain") { Text = body },
        };
        message.From.Add(MailboxAddress.Parse(from));
        message.To.Add(MailboxAddress.Parse(SupportMailbox.Address));

        using var client = new SmtpClient();
        await client.ConnectAsync(server.Host, server.Port, SecureSocketOptions.None, cancellationToken);
        await client.SendAsync(new SendRequest(message), cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);
        return messageId;
    }

    private static Uri MailServer(string connectionString)
    {
        const string prefix = "Endpoint=";
        return new Uri(connectionString.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? connectionString[prefix.Length..]
            : connectionString);
    }
}
