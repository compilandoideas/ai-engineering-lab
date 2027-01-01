using HitlSendReply.Modules.Notifications.Domain.Deliveries;
using HitlSendReply.Modules.Notifications.Infrastructure.Gateway;
using Xunit;

namespace HitlSendReply.Modules.Notifications.UnitTests.Gateway;

public class ReplyEmailTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);

    private static Delivery DeliveryOf(string body, string language = "en", string? customerMessage = null) =>
        Delivery.Queue(DeliveryId.New(), "run-1", "T-1001", "hash-1", "ana.perez@example.com", "Re: Where is my order?", body, language, Now, customerMessage);

    [Fact]
    public void The_customer_email_is_quoted_under_the_reply_line_by_line_and_escaped()
    {
        var message = ReplyEmail.Compose(DeliveryOf("Your order shipped.", customerMessage: "Where is <my> order?\nThanks, Ana"), new SmtpOptions());

        Assert.Contains("You wrote:\n> Where is <my> order?\n> Thanks, Ana", message.TextBody, StringComparison.Ordinal);
        Assert.Contains(">You wrote:</p>", message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains(">Where is &lt;my&gt; order?<br>\nThanks, Ana</p>", message.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public void A_spanish_reply_quotes_in_spanish()
    {
        var message = ReplyEmail.Compose(DeliveryOf("Su pedido fue despachado.", "es", "¿Dónde está mi pedido?"), new SmtpOptions());

        Assert.Contains("Usted escribió:\n> ¿Dónde está mi pedido?", message.TextBody, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_the_customer_email_there_is_no_quote()
    {
        var message = ReplyEmail.Compose(DeliveryOf("Your order shipped."), new SmtpOptions());

        Assert.DoesNotContain("You wrote:", message.TextBody, StringComparison.Ordinal);
        Assert.DoesNotContain("You wrote:", message.HtmlBody, StringComparison.Ordinal);
    }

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
        Assert.Contains("Your ticket: T-1001", message.TextBody, StringComparison.Ordinal);
        Assert.Contains(">Your order #A-1042 shipped on November 12.</p>", message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains(">T-1001</p>", message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("keep this reference if you write to us again", message.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public void The_text_and_the_html_are_rendered_apart()
    {
        var message = ReplyEmail.Compose(DeliveryOf("Your order shipped."), new SmtpOptions());

        Assert.StartsWith("<!DOCTYPE html>", message.HtmlBody, StringComparison.Ordinal);
        Assert.StartsWith("Your order shipped.", message.TextBody, StringComparison.Ordinal);
        Assert.DoesNotContain("<html", message.TextBody, StringComparison.Ordinal);
    }

    [Fact]
    public void Blank_lines_become_paragraphs_and_line_breaks_stay()
    {
        var message = ReplyEmail.Compose(DeliveryOf("Hello Ana,\n\nYour order shipped.\nIt arrives on November 21.\n\nBest regards."), new SmtpOptions());

        Assert.Contains(">Hello Ana,</p>", message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains(">Your order shipped.<br>\nIt arrives on November 21.</p>", message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains(">Best regards.</p>", message.HtmlBody, StringComparison.Ordinal);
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
        Assert.Contains("Su ticket: T-1001", message.TextBody, StringComparison.Ordinal);
        Assert.Contains("Recibe este correo porque escribió a support@example.com.", message.TextBody, StringComparison.Ordinal);
        Assert.Contains("<html lang=\"es\">", message.HtmlBody, StringComparison.Ordinal);
        Assert.DoesNotContain("Your ticket", message.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public void An_english_reply_says_so_in_its_html() =>
        Assert.Contains("<html lang=\"en\">", ReplyEmail.Compose(DeliveryOf("Hi."), new SmtpOptions()).HtmlBody, StringComparison.Ordinal);

    [Fact]
    public void A_language_without_templates_falls_back_to_english()
    {
        var message = ReplyEmail.Compose(DeliveryOf("Bonjour.", "fr"), new SmtpOptions());

        Assert.Contains("Your ticket: T-1001", message.TextBody, StringComparison.Ordinal);
        Assert.Contains("<html lang=\"en\">", message.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public void The_inbox_preview_is_the_start_of_the_reply()
    {
        var message = ReplyEmail.Compose(DeliveryOf("Your order shipped.\n\nBest regards."), new SmtpOptions());

        Assert.Contains("mso-hide:all;font-size:1px;line-height:1px;color:#E9EEF2;\">Your order shipped.</div>", message.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public void The_sender_is_named_in_the_language_of_the_reply()
    {
        var english = ReplyEmail.Compose(DeliveryOf("Hi."), new SmtpOptions());
        var spanish = ReplyEmail.Compose(DeliveryOf("Hola.", "es"), new SmtpOptions());

        Assert.Equal("Support", english.From.Mailboxes.Single().Name);
        Assert.Equal("Soporte", spanish.From.Mailboxes.Single().Name);
        Assert.Contains("Soporte <support@example.com>", spanish.TextBody, StringComparison.Ordinal);
        Assert.Contains(">Soporte</p>", spanish.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public void The_letterhead_dates_the_reply_in_its_language()
    {
        var english = ReplyEmail.Compose(DeliveryOf("Hi."), new SmtpOptions());
        var spanish = ReplyEmail.Compose(DeliveryOf("Hola.", "es"), new SmtpOptions());

        Assert.Contains(">December 15, 2026</td>", english.HtmlBody, StringComparison.Ordinal);
        Assert.Contains(">15 de diciembre de 2026</td>", spanish.HtmlBody, StringComparison.Ordinal);
        Assert.Contains(">support@example.com</p>", spanish.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public void The_sender_address_comes_from_the_options()
    {
        var message = ReplyEmail.Compose(DeliveryOf("Hi."), new SmtpOptions { FromAddress = "help@example.com" });

        Assert.Equal("help@example.com", message.From.Mailboxes.Single().Address);
        Assert.Contains("because you wrote to help@example.com.", message.TextBody, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_attempt_of_one_delivery_carries_the_same_message_id_and_another_delivery_another()
    {
        var delivery = DeliveryOf("Your order shipped.");
        var smtp = new SmtpOptions { FromAddress = "help@example.com" };

        var first = ReplyEmail.Compose(delivery, smtp);
        var again = ReplyEmail.Compose(delivery, smtp);
        var other = ReplyEmail.Compose(DeliveryOf("Your order shipped."), smtp);

        Assert.Equal($"delivery-{delivery.Id.Value:n}@example.com", first.MessageId);
        Assert.Equal(first.MessageId, again.MessageId);
        Assert.NotEqual(first.MessageId, other.MessageId);
    }
}
