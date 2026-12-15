using System.Collections.Frozen;
using HitlSendReply.Modules.Notifications.Domain.Deliveries;
using MimeKit;
using Scriban;

namespace HitlSendReply.Modules.Notifications.Infrastructure.Gateway;

/// <summary>
/// The email a delivery becomes: the reply as plain text and as HTML (multipart/alternative), both
/// rendered from the Scriban templates embedded in Gateway/Templates, one pair per language
/// (reply.&lt;language&gt;.txt.sbn and reply.&lt;language&gt;.html.sbn). A language without templates
/// gets the English ones. The reply's own words are never markup: the HTML template escapes them,
/// and blank lines become paragraphs.
/// </summary>
internal static class ReplyEmail
{
    private static readonly FrozenDictionary<string, (Template Text, Template Html)> Templates = LoadAll();

    public static MimeMessage Compose(Delivery delivery, SmtpOptions smtp)
    {
        var (text, html) = Templates.TryGetValue(delivery.Language, out var pair) ? pair : Templates[Delivery.DefaultLanguage];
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
            TextBody = text.Render(model),
            HtmlBody = html.Render(model),
        }.ToMessageBody();
        return message;
    }

    // Every language with both templates embedded; English must be one of them.
    private static FrozenDictionary<string, (Template Text, Template Html)> LoadAll()
    {
        var prefix = $"{typeof(ReplyEmail).Namespace}.Templates.reply.";
        var assembly = typeof(ReplyEmail).Assembly;
        var languages = assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(prefix, StringComparison.Ordinal) && name.EndsWith(".txt.sbn", StringComparison.Ordinal))
            .Select(name => name[prefix.Length..^".txt.sbn".Length]);

        var templates = languages.ToFrozenDictionary(
            language => language,
            language => (Load($"{prefix}{language}.txt.sbn"), Load($"{prefix}{language}.html.sbn")));
        return templates.ContainsKey(Delivery.DefaultLanguage)
            ? templates
            : throw new InvalidOperationException($"The {Delivery.DefaultLanguage} email templates are not embedded.");
    }

    private static Template Load(string resource)
    {
        using var stream = typeof(ReplyEmail).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"Email template '{resource}' is not embedded.");
        using var reader = new StreamReader(stream);
        var template = Template.Parse(reader.ReadToEnd(), resource);
        return template.HasErrors
            ? throw new InvalidOperationException($"Email template '{resource}' does not parse: {string.Join("; ", template.Messages)}")
            : template;
    }
}
