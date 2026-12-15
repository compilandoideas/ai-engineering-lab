using HitlSendReply.Contracts.Mailbox;
using HitlSendReply.Web.Mailbox;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace HitlSendReply.Web.UnitTests.Mailbox;

/// <summary>The email "send as a customer" puts on the wire, before any SMTP.</summary>
public sealed class CustomerMailerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 9, 30, 0, TimeSpan.Zero);

    private static CustomerMailer Mailer() => new(new ConfigurationBuilder().Build(), new FixedClock(Now));

    [Fact]
    public void A_composed_email_goes_from_the_customer_to_support_with_a_Message_ID_of_its_own()
    {
        var message = Mailer().Compose(new ComposeEmailRequest(" ana.perez@example.com ", " Where is my order? ", " Has A-1042 shipped? "));

        Assert.Equal("ana.perez@example.com", message.From.Mailboxes.Single().Address);
        Assert.Equal(SupportMailbox.Address, message.To.Mailboxes.Single().Address);
        Assert.Equal(("Where is my order?", "Has A-1042 shipped?"), (message.Subject, message.TextBody));
        Assert.Equal(Now, message.Date);
        Assert.EndsWith("@customer.example", message.MessageId);
    }

    [Fact]
    public void Every_email_gets_a_new_Message_ID()
    {
        var request = new ComposeEmailRequest("ana.perez@example.com", "Hi", "Hello");

        Assert.NotEqual(Mailer().Compose(request).MessageId, Mailer().Compose(request).MessageId);
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
