using HitlSendReply.Modules.Notifications.Domain.Deliveries;
using HitlSendReply.Modules.Notifications.Infrastructure.Gateway;
using Xunit;

namespace HitlSendReply.Modules.Notifications.UnitTests.Gateway;

public class ReplyEmailTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);

    private static Delivery DeliveryOf(string body, string language = "en") =>
        Delivery.Queue(Guid.NewGuid(), "run-1", "T-1001", "hash-1", "ana.perez@example.com", "Re: Where is my order?", body, language, Now);

    [Fact]
    public void A_reply_goes_from_support_to_the_ticket_address_with_its_subject()
    {
        var message = ReplyEmail.Compose(DeliveryOf("Your order shipped."), new SmtpOptions());

        Assert.Equal("support@example.com", message.From.Mailboxes.Single().Address);
        Assert.Equal("Support", message.From.Mailboxes.Single().Name);
        Assert.Equal("ana.perez@example.com", message.To.Mailboxes.Single().Address);
        Assert.Equal("Re: Where is my order?", message.Subject);
    }

    [Fact]
    public void A_reply_carries_the_same_text_as_plain_text_and_html_with_the_ticket_reference()
    {
        var message = ReplyEmail.Compose(DeliveryOf("Your order #A-1042 shipped on November 12."), new SmtpOptions());

        Assert.Contains("Your order #A-1042 shipped on November 12.", message.TextBody, StringComparison.Ordinal);
        Assert.Contains("Ticket T-1001. Please keep this reference if you write back.", message.TextBody, StringComparison.Ordinal);
        Assert.Contains("<p>Your order #A-1042 shipped on November 12.</p>", message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("Ticket T-1001. Please keep this reference if you write back.", message.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public void Blank_lines_become_paragraphs_and_line_breaks_stay()
    {
        var message = ReplyEmail.Compose(DeliveryOf("Hello Ana,\n\nYour order shipped.\nIt arrives on November 21.\n\nBest regards."), new SmtpOptions());

        Assert.Contains("<p>Hello Ana,</p>", message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("<p>Your order shipped.<br>\nIt arrives on November 21.</p>", message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("<p>Best regards.</p>", message.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public void The_html_never_carries_markup_from_the_reply()
    {
        var message = ReplyEmail.Compose(DeliveryOf("<script>alert(1)</script> & <b>bold</b>"), new SmtpOptions());

        Assert.DoesNotContain("<script>", message.HtmlBody, StringComparison.Ordinal);
        Assert.DoesNotContain("<b>", message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt; &amp; &lt;b&gt;bold&lt;/b&gt;", message.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public void A_spanish_reply_is_signed_in_spanish()
    {
        var message = ReplyEmail.Compose(DeliveryOf("Su pedido fue despachado el 12 de noviembre.", "es"), new SmtpOptions());

        Assert.Contains("Su pedido fue despachado el 12 de noviembre.", message.TextBody, StringComparison.Ordinal);
        Assert.Contains("Ticket T-1001. Por favor conserve esta referencia si nos vuelve a escribir.", message.TextBody, StringComparison.Ordinal);
        Assert.Contains("<html lang=\"es\">", message.HtmlBody, StringComparison.Ordinal);
        Assert.DoesNotContain("Please keep", message.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public void An_english_reply_says_so_in_its_html() =>
        Assert.Contains("<html lang=\"en\">", ReplyEmail.Compose(DeliveryOf("Hi."), new SmtpOptions()).HtmlBody, StringComparison.Ordinal);

    [Fact]
    public void A_language_without_templates_falls_back_to_english()
    {
        var message = ReplyEmail.Compose(DeliveryOf("Bonjour.", "fr"), new SmtpOptions());

        Assert.Contains("Please keep this reference", message.TextBody, StringComparison.Ordinal);
        Assert.Contains("<html lang=\"en\">", message.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public void The_sender_name_comes_from_the_options()
    {
        var message = ReplyEmail.Compose(DeliveryOf("Hi."), new SmtpOptions { FromName = "Soporte ACME", FromAddress = "soporte@example.com" });

        Assert.Contains("Soporte ACME", message.TextBody, StringComparison.Ordinal);
        Assert.Equal("soporte@example.com", message.From.Mailboxes.Single().Address);
    }
}
