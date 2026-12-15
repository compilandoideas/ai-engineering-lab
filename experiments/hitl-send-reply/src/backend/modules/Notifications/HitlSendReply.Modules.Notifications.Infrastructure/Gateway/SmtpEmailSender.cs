using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Notifications.Domain.Abstractions.Gateway;
using HitlSendReply.Modules.Notifications.Domain.Deliveries;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Options;
using MimeKit;

namespace HitlSendReply.Modules.Notifications.Infrastructure.Gateway;

/// <summary>
/// Sends each delivery as a plain-text email over SMTP (MailKit). One connection per email: replies
/// are few, and a connection that broke never carries the next one. Whatever the server or the
/// network does wrong comes back as a failed result for the delivery to count, described without the
/// server's own message.
/// </summary>
internal sealed class SmtpEmailSender(IOptions<SmtpOptions> options) : IEmailSender
{
    public async Task<Result> SendAsync(Delivery delivery, CancellationToken cancellationToken = default)
    {
        var smtp = options.Value;
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(smtp.FromName, smtp.FromAddress));
        message.To.Add(MailboxAddress.Parse(delivery.Recipient));
        message.Subject = delivery.Subject;
        message.Body = new TextPart("plain") { Text = delivery.Body };

        try
        {
            using var client = new SmtpClient();
            await client.ConnectAsync(smtp.Host, smtp.Port, smtp.Security, cancellationToken);
            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(quit: true, cancellationToken);
            return Result.Success();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return Result.Failure(DeliveryErrors.MailServer(Describe(exception)));
        }
    }

    // What is kept, logged and told to other modules about a failure: the SMTP status and the kind of
    // error, never the server's own text (it may echo addresses or other details of the email).
    private static string Describe(Exception exception) => exception switch
    {
        SmtpCommandException command => $"SMTP {(int)command.StatusCode} {command.StatusCode} ({command.ErrorCode})",
        _ => exception.GetType().Name,
    };
}
