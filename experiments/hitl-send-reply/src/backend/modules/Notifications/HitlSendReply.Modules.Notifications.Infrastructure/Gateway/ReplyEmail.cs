using System.Collections.Frozen;
using System.Globalization;
using HitlSendReply.Modules.Notifications.Domain.Deliveries;
using MimeKit;
using Scriban;
using Scriban.Runtime;

namespace HitlSendReply.Modules.Notifications.Infrastructure.Gateway;

/// <summary>
/// The email a delivery becomes: the reply as plain text and as HTML (multipart/alternative), from
/// the Scriban templates embedded in Gateway/Templates. Each language has its own template
/// (reply.&lt;language&gt;.sbn) with the words around the reply; layout.txt.sbn and layout.html.sbn
/// place them, so the two formats and every language share one design. A language without a
/// template gets English. The reply's own words are never markup: the HTML layout escapes them,
/// and blank lines become paragraphs. Under the reply goes the customer's email it answers, quoted,
/// so the customer sees what the reply is about.
/// </summary>
internal static class ReplyEmail
{
    private const string Prefix = "HitlSendReply.Modules.Notifications.Infrastructure.Gateway.Templates.";
    private const int PreviewLength = 140;

    private static readonly Template TextLayout = Load("layout.txt.sbn");
    private static readonly Template HtmlLayout = Load("layout.html.sbn");
    private static readonly FrozenDictionary<string, Template> Languages = LoadLanguages();

    public static MimeMessage Compose(Delivery delivery, SmtpOptions smtp)
    {
        var language = Languages.TryGetValue(delivery.Language, out var words) ? words : Languages[Delivery.DefaultLanguage];
        var body = delivery.Body.ReplaceLineEndings("\n").Trim();
        var paragraphs = body.Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var model = new
        {
            delivery.Subject,
            Body = body,
            Paragraphs = paragraphs,
            Preview = Preview(paragraphs),
            Quoted = delivery.CustomerMessage.Length == 0 ? [] : delivery.CustomerMessage.ReplaceLineEndings("\n").Split('\n'),
            delivery.TicketId,
            SentAt = delivery.QueuedAt,
            smtp.FromAddress,
        };

        // The language's template only sets its words (the sender's name among them); the layouts,
        // rendered next in the same context, use them.
        var globals = new ScriptObject();
        globals.Import(model);
        globals.Import("format_date", FormatDate);
        var context = new TemplateContext();
        context.PushGlobal(globals);
        language.Render(context);

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(globals["from_name"] as string, smtp.FromAddress));
        message.To.Add(MailboxAddress.Parse(delivery.Recipient));
        message.Subject = delivery.Subject;
        // The same id on every attempt of one delivery: if an email does go out twice (a process that
        // died after the server took it), a mail server or a mail client can tell it is the same one.
        message.MessageId = $"delivery-{delivery.Id.Value:n}@{MailboxAddress.Parse(smtp.FromAddress).Domain}";
        message.Body = new BodyBuilder
        {
            TextBody = TextLayout.Render(context),
            HtmlBody = HtmlLayout.Render(context),
        }.ToMessageBody();
        return message;
    }

    // For the language templates: a date in their own words, such as "15 de diciembre de 2026".
    private static readonly Func<DateTimeOffset, string, string, string> FormatDate =
        (date, format, culture) => date.ToString(format, CultureInfo.GetCultureInfo(culture));

    // What the inbox shows next to the subject: the start of the reply.
    private static string Preview(string[] paragraphs)
    {
        var first = paragraphs.FirstOrDefault()?.ReplaceLineEndings(" ") ?? "";
        return first.Length <= PreviewLength ? first : first[..PreviewLength].TrimEnd() + "…";
    }

    // Every language with a template embedded; English must be one of them.
    private static FrozenDictionary<string, Template> LoadLanguages()
    {
        var prefix = Prefix + "reply.";
        var languages = typeof(ReplyEmail).Assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(prefix, StringComparison.Ordinal) && name.EndsWith(".sbn", StringComparison.Ordinal))
            .ToFrozenDictionary(name => name[prefix.Length..^".sbn".Length], name => Load(name[Prefix.Length..]));
        return languages.ContainsKey(Delivery.DefaultLanguage)
            ? languages
            : throw new InvalidOperationException($"The {Delivery.DefaultLanguage} email template is not embedded.");
    }

    private static Template Load(string name)
    {
        using var stream = typeof(ReplyEmail).Assembly.GetManifestResourceStream(Prefix + name)
            ?? throw new InvalidOperationException($"Email template '{name}' is not embedded.");
        using var reader = new StreamReader(stream);
        var template = Template.Parse(reader.ReadToEnd(), name);
        return template.HasErrors
            ? throw new InvalidOperationException($"Email template '{name}' does not parse: {string.Join("; ", template.Messages)}")
            : template;
    }
}
