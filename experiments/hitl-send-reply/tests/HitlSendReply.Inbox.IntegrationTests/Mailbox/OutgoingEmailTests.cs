using HitlSendReply.Contracts.Mailbox;
using HitlSendReply.Inbox.Mailbox;
using Xunit;

namespace HitlSendReply.Inbox.IntegrationTests.Mailbox;

/// <summary>What the simulator may send as a customer. No container: only the rule.</summary>
public sealed class OutgoingEmailTests
{
    [Fact]
    public void An_email_with_a_sender_a_subject_and_a_text_can_be_sent() =>
        Assert.Null(OutgoingEmail.Problem(new SendCustomerEmailRequest("eduardo@example.com", "My sneakers", "They arrived torn.\nI want a refund.")));

    [Theory]
    [InlineData("", "Subject", "Body", "sender")]
    [InlineData("not an address", "Subject", "Body", "sender")]
    [InlineData("a@example.com, b@example.com", "Subject", "Body", "sender")]
    [InlineData("Eduardo <eduardo@example.com>", "Subject", "Body", "sender")]
    [InlineData("eduardo@example.com\r\nBcc: other@example.com", "Subject", "Body", "sender")]
    [InlineData("eduardo@example.com", "", "Body", "subject")]
    [InlineData("eduardo@example.com", "Subject\r\nBcc: other@example.com", "Body", "subject")]
    [InlineData("eduardo@example.com", "Subject", "  ", "message")]
    public void An_email_that_is_not_one_sender_one_line_of_subject_and_a_text_is_refused(string from, string subject, string body, string about) =>
        Assert.Contains(about, OutgoingEmail.Problem(new SendCustomerEmailRequest(from, subject, body)), StringComparison.Ordinal);

    [Fact]
    public void A_subject_or_a_text_too_long_is_refused()
    {
        Assert.NotNull(OutgoingEmail.Problem(new SendCustomerEmailRequest("a@example.com", new string('s', OutgoingEmail.MaxSubject + 1), "Body")));
        Assert.NotNull(OutgoingEmail.Problem(new SendCustomerEmailRequest("a@example.com", "Subject", new string('b', OutgoingEmail.MaxBody + 1))));
    }
}
