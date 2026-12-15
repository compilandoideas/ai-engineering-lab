using HitlSendReply.Modules.Notifications.Domain.Deliveries;
using MimeKit;
using Scriban;

namespace HitlSendReply.Modules.Notifications.Infrastructure.Gateway;

/// <summary>
/// The email a delivery becomes: the reply as plain text and as HTML (multipart/alternative), both
/// rendered from the Scriban templates embedded in Gateway/Templates. The reply's own words are
/// never markup: the HTML template escapes them, and blank lines become paragraphs.
/// </summary>
internal static class ReplyEmail
{
    private static readonly Template Text = Load("reply.txt.sbn");
    private static readonly Template Html = Load("reply.html.sbn");

    public static MimeMessage Compose(Delivery delivery, SmtpOptions smtp)
    {
        var body = delivery.Body.ReplaceLineEndings("\n").Trim();
        var model = new
        {
            delivery.Subject,
            Body = body,
            Paragraphs = body.Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            delivery.TicketId,
            smtp.FromName,
            smtp.FromAddress,
        };

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(smtp.FromName, smtp.FromAddress));
        message.To.Add(MailboxAddress.Parse(delivery.Recipient));
        message.Subject = delivery.Subject;
        message.Body = new BodyBuilder
        {
            TextBody = Text.Render(model),
            HtmlBody = Html.Render(model),
        }.ToMessageBody();
        return message;
    }

    private static Template Load(string name)
    {
        var resource = $"{typeof(ReplyEmail).Namespace}.Templates.{name}";
        using var stream = typeof(ReplyEmail).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"Email template '{resource}' is not embedded.");
        using var reader = new StreamReader(stream);
        var template = Template.Parse(reader.ReadToEnd(), name);
        return template.HasErrors
            ? throw new InvalidOperationException($"Email template '{name}' does not parse: {string.Join("; ", template.Messages)}")
            : template;
    }
}
