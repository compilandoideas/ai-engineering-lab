using HitlSendReply.Contracts.Mailbox;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using MimeKit.Utils;

namespace HitlSendReply.Web.Mailbox;

/// <summary>
/// "Send as a customer" on the inbox screen: the email goes over SMTP to the mail server (Mailpit),
/// as any customer's would, and the Inbox service receives it from there. The "mailpit" connection
/// string from the AppHost (Endpoint=smtp://host:port) says where; Mailpit speaks no TLS.
/// </summary>
public sealed class CustomerMailer(IConfiguration configuration, TimeProvider clock)
{
    public const string MailServerName = "mailpit";

    /// <summary>The email a customer would send to support. Its Message-ID is new each time.</summary>
    public MimeMessage Compose(ComposeEmailRequest request)
    {
        var message = new MimeMessage
        {
            MessageId = MimeUtils.GenerateMessageId("customer.example"),
            Date = clock.GetUtcNow(),
            Subject = request.Subject.Trim(),
            Body = new TextPart("plain") { Text = request.Body.Trim() },
        };
        message.From.Add(MailboxAddress.Parse(request.From.Trim()));
        message.To.Add(MailboxAddress.Parse(SupportMailbox.Address));
        return message;
    }

    /// <summary>Sends the email and returns its Message-ID.</summary>
    public async Task<string> SendAsync(ComposeEmailRequest request, CancellationToken cancellationToken)
    {
        var server = MailServer(configuration.GetConnectionString(MailServerName)
            ?? throw new InvalidOperationException($"The \"{MailServerName}\" connection string is not configured."));
        var message = Compose(request);

        using var client = new SmtpClient();
        await client.ConnectAsync(server.Host, server.Port, SecureSocketOptions.None, cancellationToken);
        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);
        return message.MessageId ?? throw new InvalidOperationException("The email has no Message-ID.");
    }

    private static Uri MailServer(string connectionString)
    {
        const string prefix = "Endpoint=";
        return new Uri(connectionString.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? connectionString[prefix.Length..]
            : connectionString);
    }
}
